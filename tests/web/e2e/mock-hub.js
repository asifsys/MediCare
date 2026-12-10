/*
 * Minimal SignalR (JSON protocol over WebSockets) server that imitates Telemedicine.Api's TelemedHub, plus the
 * session/presence REST endpoints. It mirrors the C# rules: only the appointment's patient and doctor may join,
 * the newcomer is told who is already in the room, signals only reach peers in the same room.
 */
const { WebSocketServer } = require(require('child_process').execSync('npm root -g').toString().trim() + '/@mermaid-js/mermaid-cli/node_modules/ws');
const crypto = require('crypto');
const RS = '\x1e';

function attach(server, ctx) {
  const sessions = [];                 // { id, appointmentId, roomName, patientId, doctorId, status }
  const conns = new Map();             // connectionId -> { ws, user, room, role, name }
  const wss = new WebSocketServer({ noServer: true });

  const to = (c, target, ...args) => c.ws.readyState === 1 && c.ws.send(JSON.stringify({ type: 1, target, arguments: args }) + RS);
  const inRoom = (room, exceptId) => [...conns.entries()].filter(([id, c]) => c.room === room && id !== exceptId);

  server.on('upgrade', (req, socket, head) => {
    const url = new URL(req.url, 'http://x');
    if (!url.pathname.startsWith('/hubs/telemed')) return socket.destroy();
    const user = ctx.userFromToken(url.searchParams.get('access_token'));
    if (!user) { socket.write('HTTP/1.1 401 Unauthorized\r\n\r\n'); return socket.destroy(); }
    wss.handleUpgrade(req, socket, head, ws => {
      const id = url.searchParams.get('id');
      const c = { ws, user, room: null, role: null, name: user.name };
      conns.set(id, c);
      let shook = false;
      const ping = setInterval(() => ws.readyState === 1 && ws.send('{"type":6}' + RS), 8000);
      ws.on('message', buf => {
        for (const part of buf.toString().split(RS).filter(Boolean)) {
          const m = JSON.parse(part);
          if (!shook) { shook = true; ws.send('{}' + RS); continue; }
          if (m.type !== 1) continue;
          Promise.resolve().then(() => invoke(id, c, m.target, m.arguments)).then(
            result => m.invocationId && ws.send(JSON.stringify({ type: 3, invocationId: m.invocationId, result }) + RS),
            err => m.invocationId && ws.send(JSON.stringify({ type: 3, invocationId: m.invocationId, error: 'An unexpected error occurred invoking \'' + m.target + '\' on the server. HubException: ' + err.message }) + RS));
        }
      });
      ws.on('close', () => { clearInterval(ping); leave(id, c); conns.delete(id); });
    });
  });

  function leave(id, c) {
    if (!c.room) return;
    inRoom(c.room, id).forEach(([, o]) => to(o, 'peer-left', { connectionId: id, role: c.role }));
    c.room = null;
  }

  function invoke(id, c, target, args) {
    if (target === 'JoinRoom') {
      const s = sessions.find(x => x.roomName === args[0]);
      if (!s || (s.patientId !== c.user.id && s.doctorId !== c.user.id)) throw new Error('You are not a participant of this consultation.');
      if (s.status === 'Ended') throw new Error('This consultation has already ended.');
      c.room = args[0]; c.role = s.doctorId === c.user.id ? 'Doctor' : 'Patient';
      const peers = inRoom(c.room, id).map(([pid, o]) => ({ connectionId: pid, role: o.role, name: o.name }));
      peers.forEach(p => to(conns.get(p.connectionId), 'peer-joined', { connectionId: id, role: c.role, name: c.name }));
      to(c, 'joined', { roomName: c.room, role: c.role, connectionId: id, peers });
      return;
    }
    if (target === 'LeaveRoom') { leave(id, c); return; }
    if (target === 'SendSignal') {
      const t = conns.get(args[0]);
      if (c.room && t && t.room === c.room) to(t, 'signal', { from: id, role: c.role, signal: args[1] });
      return;
    }
    if (target === 'SendChatMessage') {
      if (!c.room || c.room !== args[0]) return;
      inRoom(c.room).forEach(([, o]) => to(o, 'chat', { from: c.user.id, name: c.name, role: c.role, message: String(args[1]).slice(0, 2000), at: new Date().toISOString() }));
      return;
    }
    throw new Error('Method does not exist.');
  }

  // REST: POST /telemed/sessions, POST /telemed/sessions/{id}/end, GET /telemed/appointments/{id}/presence
  function handle(req, p, body, me, send) {
    let g;
    if (req.method === 'POST' && p === '/telemed/sessions') {
      const a = ctx.state.appts.find(x => x.id === body.appointmentId);
      if (!a || (a.patientId !== me.id && a.doctorId !== me.id)) { send(404, { error: { message: 'Appointment not found.' } }); return true; }
      if (!['Confirmed', 'InProgress'].includes(a.status)) { send(409, { error: { message: 'Appointment must be confirmed before a video session can start.' } }); return true; }
      let s = sessions.find(x => x.appointmentId === a.id);
      if (!s) { s = { id: crypto.randomUUID(), appointmentId: a.id, roomName: 'room-' + a.id, patientId: a.patientId, doctorId: a.doctorId, status: 'Active' }; sessions.push(s); }
      send(200, { sessionId: s.id, roomName: s.roomName, token: 'opaque', provider: 'WebRTC' }); return true;
    }
    if ((g = /^\/telemed\/sessions\/([^/]+)\/end$/.exec(p)) && req.method === 'POST') {
      const s = sessions.find(x => x.id === g[1]); if (s) s.status = 'Ended'; send(204); return true;
    }
    if ((g = /^\/telemed\/appointments\/([^/]+)\/presence$/.exec(p))) {
      const s = sessions.find(x => x.appointmentId === g[1]);
      if (!s) { send(200, { exists: false, patientOnline: false, doctorOnline: false }); return true; }
      const on = role => [...conns.values()].some(c => c.room === s.roomName && c.role === role);
      send(200, { exists: true, status: s.status, patientOnline: on('Patient'), doctorOnline: on('Doctor') }); return true;
    }
    return false;
  }

  // SignalR negotiate (HTTP) - the client posts here before opening the WebSocket.
  function negotiate(req, res, send) {
    const id = crypto.randomUUID();
    send(200, { negotiateVersion: 1, connectionId: id, connectionToken: id, availableTransports: [{ transport: 'WebSockets', transferFormats: ['Text', 'Binary'] }] });
  }
  return { handle, negotiate };
}
module.exports = { attach };
