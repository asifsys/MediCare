/*
 * Telehealth room (browser side).
 *
 * HOW IT WORKS
 *  1. POST /telemed/sessions creates (or re-opens) the video session of an appointment. Only the doctor and the
 *     patient of that appointment are allowed; the Telemedicine service checks the signed-in user.
 *  2. Both browsers open the SignalR hub and call JoinRoom(roomName). The hub only lets the two participants in.
 *  3. The hub tells each side who else is in the room. Exactly ONE side (the one with the smaller connection id)
 *     creates a WebRTC "offer"; the other answers. Offer, answer and ICE candidates travel through the hub
 *     (SendSignal). After that, audio and video flow directly between the two browsers (peer to peer).
 *  4. Chat messages go through the same hub.
 *
 * Provider "WebRTC" (default) needs no account. If the service is switched to Twilio, this page falls back to the
 * existing Twilio modal (VideoCall).
 */
(function (window) {
    'use strict';

    const ICE = (window.__MEDICARE__ && window.__MEDICARE__.iceServers && window.__MEDICARE__.iceServers.length)
        ? window.__MEDICARE__.iceServers
        : [{ urls: 'stun:stun.l.google.com:19302' }];

    async function openLocalMedia(onStatus) {
        try {
            return await navigator.mediaDevices.getUserMedia({ video: true, audio: true });
        } catch (e) {
            // No camera or camera refused: continue with audio only so the consultation is still possible.
            try {
                onStatus('Camera unavailable - joining with audio only.');
                return await navigator.mediaDevices.getUserMedia({ video: false, audio: true });
            } catch (e2) {
                throw new Error('Allow camera/microphone access in the browser (the page must be opened on http://localhost or https).');
            }
        }
    }

    // opts: { appointmentId, localVideo, remoteVideo, onStatus(text), onPeers({patientOnline, doctorOnline}), onChat(msg) }
    async function join(opts) {
        const status = opts.onStatus || (() => { });
        status('Preparing the consultation...');

        const r = await Api.post('/telemed/sessions', { appointmentId: opts.appointmentId });
        const session = r.data || r;
        if (String(session.provider || '').toLowerCase() !== 'webrtc') {
            // Twilio mode: reuse the existing modal component.
            if (window.VideoCall) VideoCall.open({ sessionId: session.sessionId, roomName: session.roomName, token: session.token, provider: session.provider });
            throw new Error('This server uses the Twilio provider; the video window was opened separately.');
        }

        const local = await openLocalMedia(status);
        if (opts.localVideo) { opts.localVideo.srcObject = local; opts.localVideo.muted = true; }

        const hub = new signalR.HubConnectionBuilder()
            .withUrl((window.__MEDICARE__ && window.__MEDICARE__.telemedHub) || 'http://localhost:7201/hubs/telemed',
                { accessTokenFactory: () => Api.tokens.access })
            .withAutomaticReconnect()
            .build();

        const peers = {};          // connectionId -> { pc, pendingCandidates, role }
        let myId = null;
        let remoteStream = null;

        function sendSignal(target, payload) {
            return hub.invoke('SendSignal', target, JSON.stringify(payload)).catch(e => console.warn('signal failed', e));
        }

        function makePeer(peerId, role) {
            if (peers[peerId]) closePeer(peerId);
            const pc = new RTCPeerConnection({ iceServers: ICE });
            const entry = { pc, pendingCandidates: [], role };
            peers[peerId] = entry;

            local.getTracks().forEach(t => pc.addTrack(t, local));
            pc.ontrack = ev => {
                remoteStream = ev.streams[0];
                if (opts.remoteVideo) opts.remoteVideo.srcObject = remoteStream;
            };
            pc.onicecandidate = ev => { if (ev.candidate) sendSignal(peerId, { type: 'candidate', candidate: ev.candidate }); };
            pc.onconnectionstatechange = () => {
                if (pc.connectionState === 'connected') status('Connected with the ' + (role || 'other participant').toLowerCase() + '.');
                else if (pc.connectionState === 'failed') {
                    status('Connection failed. This can happen behind strict firewalls; a TURN server may be required (see README).');
                } else if (pc.connectionState === 'disconnected') status('Connection interrupted - trying to recover...');
            };
            return entry;
        }

        function closePeer(peerId) {
            const e = peers[peerId];
            if (!e) return;
            try { e.pc.close(); } catch { }
            delete peers[peerId];
            if (opts.remoteVideo) opts.remoteVideo.srcObject = null;
        }

        async function startOffer(peerId, role) {
            const { pc } = makePeer(peerId, role);
            const offer = await pc.createOffer();
            await pc.setLocalDescription(offer);
            await sendSignal(peerId, { type: 'offer', sdp: pc.localDescription });
        }

        // The side with the smaller connection id starts the call, so the two sides never both offer at once.
        function iShouldOffer(peerId) { return myId < peerId; }

        async function onSignal(msg) {
            const data = JSON.parse(msg.signal);
            let entry = peers[msg.from];
            if (data.type === 'offer') {
                entry = makePeer(msg.from, msg.role);
                await entry.pc.setRemoteDescription(data.sdp);
                const answer = await entry.pc.createAnswer();
                await entry.pc.setLocalDescription(answer);
                await sendSignal(msg.from, { type: 'answer', sdp: entry.pc.localDescription });
                entry.pendingCandidates.splice(0).forEach(c => entry.pc.addIceCandidate(c).catch(() => { }));
            } else if (data.type === 'answer' && entry) {
                await entry.pc.setRemoteDescription(data.sdp);
                entry.pendingCandidates.splice(0).forEach(c => entry.pc.addIceCandidate(c).catch(() => { }));
            } else if (data.type === 'candidate' && entry) {
                if (entry.pc.remoteDescription) await entry.pc.addIceCandidate(data.candidate).catch(() => { });
                else entry.pendingCandidates.push(data.candidate);
            }
        }

        hub.on('signal', msg => { onSignal(msg).catch(e => console.error('signal error', e)); });
        hub.on('peer-joined', p => {
            status((p.role || 'Participant') + ' joined.');
            if (opts.onPeers) opts.onPeers({ [p.role === 'Patient' ? 'patientOnline' : 'doctorOnline']: true });
            if (myId && iShouldOffer(p.connectionId)) startOffer(p.connectionId, p.role).catch(e => console.error(e));
        });
        hub.on('peer-left', p => {
            closePeer(p.connectionId);
            status((p.role || 'The other participant') + ' left the call.');
            if (opts.onPeers) opts.onPeers({ [p.role === 'Patient' ? 'patientOnline' : 'doctorOnline']: false });
        });
        hub.on('chat', m => { if (opts.onChat) opts.onChat(m); });
        hub.onreconnected(async () => {
            // Connection ids change after a reconnect; rejoin the room so the other side can offer again.
            try { await hub.invoke('JoinRoom', session.roomName); } catch (e) { status(e.message || 'Could not rejoin the call.'); }
        });

        await hub.start();
        const joined = await new Promise(async (resolve, reject) => {
            hub.on('joined', resolve);
            try { await hub.invoke('JoinRoom', session.roomName); } catch (e) { reject(new Error(e.message || 'Could not join the room.')); }
        });
        myId = joined.connectionId;
        const myRole = joined.role;

        if (joined.peers && joined.peers.length) {
            joined.peers.forEach(p => {
                if (opts.onPeers) opts.onPeers({ [p.role === 'Patient' ? 'patientOnline' : 'doctorOnline']: true });
                if (iShouldOffer(p.connectionId)) startOffer(p.connectionId, p.role).catch(e => console.error(e));
            });
            status('Connecting...');
        } else {
            status(myRole === 'Doctor' ? 'Waiting for the patient to join...' : 'Waiting for the doctor to join...');
        }
        if (opts.onPeers) opts.onPeers({ [myRole === 'Patient' ? 'patientOnline' : 'doctorOnline']: true });

        return {
            session,
            role: myRole,
            toggleMic() { const t = local.getAudioTracks()[0]; if (!t) return false; t.enabled = !t.enabled; return t.enabled; },
            toggleCam() { const t = local.getVideoTracks()[0]; if (!t) return false; t.enabled = !t.enabled; return t.enabled; },
            sendChat(text) { return hub.invoke('SendChatMessage', session.roomName, text); },
            // Leaves the room but keeps the session open so the person can come back after a dropped connection.
            async leave() {
                Object.keys(peers).forEach(closePeer);
                local.getTracks().forEach(t => t.stop());
                try { await hub.invoke('LeaveRoom', session.roomName); } catch { }
                try { await hub.stop(); } catch { }
            },
            // Doctor only: closes the consultation for both people.
            async endForEveryone() {
                await Api.post('/telemed/sessions/' + session.sessionId + '/end', {});
            }
        };
    }

    // Polls whether the patient has connected, for the doctor's appointment list.
    async function presence(appointmentId) {
        try { const r = await Api.get('/telemed/appointments/' + appointmentId + '/presence', { silent: true }); return r.data || r; }
        catch { return null; }
    }

    window.Telehealth = { join, presence };
})(window);
