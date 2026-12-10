(function ($) {
    let hub = null;
    let room = null;
    let localVideoTrack = null;
    let localAudioTrack = null;
    let currentSession = null;
    let micEnabled = true;
    let camEnabled = true;

    async function start(session) {
        currentSession = session;
        $('#vcRoomName').text(session.roomName);
        $('#vcStatus').text('Connecting…').removeClass('bg-success bg-danger').addClass('bg-warning');

        // 1. Get local media
        try {
            const stream = await navigator.mediaDevices.getUserMedia({ video: true, audio: true });
            $('#vcLocalVideo')[0].srcObject = stream;
            localVideoTrack = stream.getVideoTracks()[0];
            localAudioTrack = stream.getAudioTracks()[0];
        } catch (e) {
            Toast.error('Camera/microphone access denied', e.message);
            return;
        }

        // 2. Connect to SignalR for chat/signaling state
        try {
            hub = new signalR.HubConnectionBuilder()
                .withUrl(((window.__MEDICARE__ && window.__MEDICARE__.telemedHub) || 'http://localhost:7201/hubs/telemed') + '?access_token=' + Api.tokens.access)
                .withAutomaticReconnect()
                .build();

            hub.on('peer-joined', ({ connectionId }) => {
                console.log('Peer joined:', connectionId);
                Toast.info('Peer joined', 'The other participant has connected.');
            });

            hub.on('peer-left', () => {
                Toast.info('Peer left', 'The other participant has disconnected.');
            });

            hub.on('chat', ({ from, message }) => {
                console.log('Chat:', from, message);
            });

            await hub.start();
            await hub.invoke('JoinRoom', session.roomName);
        } catch (e) {
            console.warn('SignalR connect failed:', e);
        }

        // 3. Connect to Twilio Video with the issued token
        try {
            room = await Twilio.Video.connect(session.token, {
                name: session.roomName,
                tracks: [localVideoTrack, localAudioTrack],
                dominantSpeaker: true,
                networkQuality: { local: 1, remote: 1 }
            });

            $('#vcStatus').text('Connected').removeClass('bg-warning bg-danger').addClass('bg-success');
            renderRemoteParticipants();

            room.on('participantConnected', p => {
                Toast.success('Connected', `${p.identity} joined.`);
                renderRemoteParticipants();
            });

            room.on('participantDisconnected', p => {
                Toast.info('Disconnected', `${p.identity} left.`);
                renderRemoteParticipants();
            });

            room.on('disconnected', () => {
                Toast.warn('Call ended', 'The video call has ended.');
                stop();
            });
        } catch (e) {
            console.error(e);
            $('#vcStatus').text('Failed').removeClass('bg-warning bg-success').addClass('bg-danger');
            Toast.error('Video connection failed', e.message);
        }
    }

    function renderRemoteParticipants() {
        if (!room) return;
        const container = $('#vcRemoteContainer').empty();
        const participants = Array.from(room.participants.values());

        if (!participants.length) {
            container.html(`
                <div class="text-center text-muted py-5">
                    <div class="spinner-border"></div>
                    <p class="mt-3">Waiting for the other participant…</p>
                </div>`);
            return;
        }

        participants.forEach(p => {
            const divId = 'remote-' + p.sid;
            container.append(`<div id="${divId}" class="vc-remote-tile"></div>`);
            p.tracks.forEach(pub => {
                if (pub.isSubscribed && pub.track) {
                    container.find('#' + divId).append(pub.track.attach());
                }
            });
            p.on('trackSubscribed', track => {
                container.find('#' + divId).append(track.attach());
            });
            p.on('trackUnsubscribed', track => track.detach().forEach(el => el.remove()));
        });
    }

    async function stop() {
        try {
            if (hub) { await hub.invoke('LeaveRoom', currentSession?.roomName).catch(() => { }); await hub.stop(); hub = null; }
        } catch { }

        if (room) {
            room.localParticipant.tracks.forEach(pub => {
                try { pub.track.stop(); pub.track.detach().forEach(el => el.remove()); } catch { }
            });
            room.disconnect();
            room = null;
        }

        if (localVideoTrack) { localVideoTrack.stop(); localVideoTrack = null; }
        if (localAudioTrack) { localAudioTrack.stop(); localAudioTrack = null; }

        const localStream = $('#vcLocalVideo')[0].srcObject;
        if (localStream) localStream.getTracks().forEach(t => t.stop());
        $('#vcLocalVideo')[0].srcObject = null;

        if (currentSession?.sessionId) {
            try {
                await Api.post(`/telemed/sessions/${currentSession.sessionId}/end`, {}, { silent: true });
            } catch { }
        }

        currentSession = null;
        bootstrap.Modal.getOrCreateInstance('#videoCallModal').hide();
        Toast.info('Call ended', 'Your consultation session has ended.');
    }

    function toggleMic() {
        micEnabled = !micEnabled;
        if (localAudioTrack) localAudioTrack.enabled = micEnabled;
        $('#btnToggleMic').toggleClass('btn-danger', !micEnabled);
        $('#btnToggleMic').find('i').toggleClass('bi-mic-fill', micEnabled).toggleClass('bi-mic-mute-fill', !micEnabled);
    }

    function toggleCam() {
        camEnabled = !camEnabled;
        if (localVideoTrack) localVideoTrack.enabled = camEnabled;
        $('#btnToggleCam').toggleClass('btn-danger', !camEnabled);
        $('#btnToggleCam').find('i').toggleClass('bi-camera-video-fill', camEnabled).toggleClass('bi-camera-video-off-fill', !camEnabled);
    }

    async function open(session) {
        const modal = bootstrap.Modal.getOrCreateInstance('#videoCallModal');
        modal.show();
        $('#videoCallModal').one('shown.bs.modal', () => start(session));
    }

    $(function () {
        $('#btnEndCall').on('click', stop);
        $('#btnToggleMic').on('click', toggleMic);
        $('#btnToggleCam').on('click', toggleCam);
    });

    window.VideoCall = { open, stop };
})(jQuery);