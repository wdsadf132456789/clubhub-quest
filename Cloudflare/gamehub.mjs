import { DurableObject } from "cloudflare:workers";

const scenes = new Set(["DormRoom", "ClubCenter", "PracticeRoom", "LoungeRoom", "LoftDorm", "NeonLanes", "CoralCove", "ShootingRange"]);
const roomLifetime = 6 * 60 * 60 * 1000;

function allowedOrigin(origin) {
  return origin === "https://clubhub-gamehub.merku.workers.dev" ||
    origin === "https://unitytest.merkurrrr.com" ||
    /^http:\/\/(localhost|127\.0\.0\.1)(:\d+)?$/.test(origin ?? "");
}

function json(body, status = 200, origin) {
  const headers = { "Cache-Control": "no-store" };
  if (allowedOrigin(origin)) {
    headers["Access-Control-Allow-Origin"] = origin;
    headers["Vary"] = "Origin";
  }
  return Response.json(body, { status, headers });
}

export class GameRoom extends DurableObject {
  sockets() { return this.ctx.getWebSockets().filter(ws => ws.readyState === WebSocket.OPEN); }

  broadcast(packet, except) {
    const message = JSON.stringify(packet);
    for (const ws of this.sockets()) {
      if (ws !== except) ws.send(message);
    }
  }

  async fetch(request) {
    if (request.headers.get("Upgrade")?.toLowerCase() !== "websocket")
      return json({ error: "WebSocket required." }, 426);
    const peers = this.sockets();
    if (peers.length >= 8) return json({ error: "Room is full." }, 409);

    const [client, server] = Object.values(new WebSocketPair());
    const id = crypto.randomUUID();
    this.ctx.acceptWebSocket(server);
    server.serializeAttachment({ id, last: 0 });
    server.send(JSON.stringify({
      type: "welcome", avatarV1: true, voiceV1: true, id, count: peers.length + 1,
      players: peers.map(ws => ws.deserializeAttachment()?.pose).filter(Boolean),
    }));
    this.broadcast({ type: "presence", count: peers.length + 1 }, server);
    return new Response(null, { status: 101, webSocket: client });
  }

  webSocketMessage(ws, message) {
    const player = ws.deserializeAttachment();
    if (player?.role) { ws.close(1000, "Camera pairing removed"); return; }
    if (!player) return;
    if (typeof message !== "string") {
      // Voice frames are 50 ms of G.711 mu-law at 16 kHz (800 bytes).
      if (!(message instanceof ArrayBuffer) || message.byteLength < 1 || message.byteLength > 1200) return;
      // Token bucket: 20 frames/s is real time, allow up to 30/s with a burst of 8 so
      // frames bunched by Wi-Fi/TCP jitter are relayed instead of silently dropped.
      const now = Date.now();
      this.voiceBudget ??= new Map();
      const budget = this.voiceBudget.get(ws) ?? { tokens: 8, at: now };
      budget.tokens = Math.min(8, budget.tokens + (now - budget.at) * 0.03);
      budget.at = now;
      this.voiceBudget.set(ws, budget);
      if (budget.tokens < 1) return;
      budget.tokens -= 1;
      const out = new Uint8Array(36 + message.byteLength);
      for (let i = 0; i < 36; i++) out[i] = player.id.charCodeAt(i);
      out.set(new Uint8Array(message), 36);
      for (const peer of this.sockets()) if (peer !== ws) peer.send(out.buffer);
      return;
    }
    if (message.length > 1536) return;
    if (Date.now() - player.last < 40) return;
    let input;
    try { input = JSON.parse(message); } catch { return; }
    if (!input || input.type !== "pose" || !scenes.has(input.scene) ||
        ![input.x, input.y, input.z, input.yaw].every(Number.isFinite) ||
        Math.abs(input.x) > 40 || Math.abs(input.z) > 40 || Math.abs(input.y) > 15 ||
        input.yaw < 0 || input.yaw > 360) return;

    const { pitch = 0, roll = 0 } = input;
    if (![pitch, roll].every(angle => Number.isFinite(angle) && angle >= 0 && angle <= 360)) return;

    player.last = Date.now();
    const round = value => Math.round(value * 100) / 100;
    player.pose = {
      id: player.id, scene: input.scene, x: round(input.x), y: round(input.y),
      z: round(input.z), yaw: round(input.yaw), pitch: round(pitch), roll: round(roll),
    };
    const pose = player.pose;
    if (typeof input.label === "string" && /^[A-Z0-9_-]{1,14}$/.test(input.label)) pose.label = input.label;
    if (typeof input.look === "string" && /^[a-f0-9]{14}$/.test(input.look)) pose.look = input.look;
    for (const key of ["left", "right"]) {
      const h = input[key];
      if (Array.isArray(h) && h.length === 6 && h.every(Number.isFinite) &&
          Math.hypot(h[0]-pose.x, h[1]-pose.y, h[2]-pose.z) <= 2.1 &&
          h.slice(3).every(n => n >= 0 && n <= 360)) pose[key] = h.map(round);
    }
    const p = input.prop;
    if (Array.isArray(p) && p.length === 11 && p.every(Number.isFinite) &&
        Number.isInteger(p[0]) && p[0] >= 1 && p[0] <= 5 && [0,1].includes(p[10]) &&
        Math.hypot(p[1]-pose.x,p[2]-pose.y,p[3]-pose.z) <= 3 &&
        p.slice(4,7).every(n => n >= 0 && n <= 360) && Math.hypot(...p.slice(7,10)) <= 13 &&
        !this.sockets().some(peer => {
          if (peer === ws) return false;
          const other = peer.deserializeAttachment();
          return other?.pose?.scene === pose.scene && other.pose.prop?.[0] === p[0] &&
            other.pose.prop[10] === 1 && player.last - other.last < 4000;
        })) pose.prop = p.map(round);
    if (pose.scene === "NeonLanes" && Array.isArray(input.best) && input.best.length === 5 &&
        input.best.every(n => Number.isInteger(n) && n >= 0 && n <= 10)) pose.best = input.best;
    if (pose.scene === "ShootingRange" && Array.isArray(input.best) && input.best.length === 1 &&
        Number.isInteger(input.best[0]) && input.best[0] >= 0 && input.best[0] <= 9999) pose.best = input.best;
    // A joining player should never replay a completed throw.
    ws.serializeAttachment(pose.prop?.[10] === 0 ? {...player, pose: {...pose, prop: null}} : player);
    this.broadcast({ type: "pose", pose: player.pose }, ws);
  }

  webSocketClose(ws) {
    this.voiceBudget?.delete(ws);
    const attachment = ws.deserializeAttachment();
    if (attachment?.role) return;
    const id = attachment?.id;
    const remaining = this.sockets().filter(peer => peer !== ws).length;
    if (id) this.broadcast({ type: "left", id, count: remaining }, ws);
    if (ws.readyState === WebSocket.OPEN) ws.close();
  }
}

async function newRoom(db) {
  const now = Date.now();
  const values = crypto.getRandomValues(new Uint16Array(8));
  for (const value of values) {
    const code = String(value % 10000).padStart(4, "0");
    const result = await db.prepare(
      "INSERT INTO rooms(code, actor, expires_at) VALUES (?, ?, ?) " +
      "ON CONFLICT(code) DO UPDATE SET actor=excluded.actor, expires_at=excluded.expires_at " +
      "WHERE rooms.expires_at <= ?"
    ).bind(code, crypto.randomUUID(), now + roomLifetime, now).run();
    if (result.meta.changes === 1) return code;
  }
  return null;
}

export default {
  async fetch(request, env) {
    const { pathname } = new URL(request.url);
    const origin = request.headers.get("Origin");
    if (pathname === "/api/health") return json({ gameHub: "online" }, 200, origin);
    if (pathname === "/api/rooms" && request.method === "POST") {
      if (!allowedOrigin(origin)) return json({ error: "Use the ClubHub client." }, 403);
      const code = await newRoom(env.ROOMS);
      return code ? json({ code }, 201, origin) : json({ error: "No available room code." }, 503, origin);
    }

    const match = /^\/api\/rooms\/([0-9]{4})\/socket$/.exec(pathname);
    if (match && request.method === "GET") {
      if (!allowedOrigin(origin)) return json({ error: "Use the ClubHub client." }, 403);
      const room = await env.ROOMS.prepare(
        "SELECT actor FROM rooms WHERE code = ? AND expires_at > ?"
      ).bind(match[1], Date.now()).first();
      if (!room) return json({ error: "Room has expired or does not exist." }, 404, origin);
      return env.GAME_ROOMS.getByName(room.actor).fetch(request);
    }
    if (!pathname.startsWith("/api/") && env.ASSETS) {
      const paths = Object.hasOwn(env.WEB_BUILD_PARTS ?? {}, pathname) && env.WEB_BUILD_PARTS[pathname];
      if (!paths) {
        const asset = await env.ASSETS.fetch(request);
        const contentType = pathname === "/" || pathname === "/index.html"
          ? "text/html; charset=utf-8"
          : /^\/Build\/[^/]+\.loader\.js$/.test(pathname) ? "application/javascript" : null;
        if (!asset.ok || !contentType) return asset;

        if (contentType.startsWith("text/html") && request.method === "GET") {
          const html = (await asset.text()).replaceAll("https://clubhub-gamehub.masd63812.workers.dev", "https://clubhub-gamehub.merku.workers.dev");
          const headers = new Headers(asset.headers);
          for (const key of ["Content-Encoding","Content-Length","ETag"]) headers.delete(key);
          headers.set("Content-Type", contentType);
          headers.set("Cache-Control", "no-store");
          return new Response(html, {headers});
        }
        const response = new Response(asset.body, asset);
        response.headers.set("Content-Type", contentType);
        if (contentType.startsWith("text/html")) response.headers.set("Cache-Control", "no-cache");
        return response;
      }
      const contentType = pathname.endsWith(".wasm.br") ? "application/wasm" :
        pathname.endsWith(".js.br") ? "application/javascript" : "application/octet-stream";
      const headers = {
        "Content-Type": contentType,
        "Content-Encoding": "br",
        "Cache-Control": "public, max-age=300",
      };
      if (request.method === "HEAD") return new Response(null, { headers });
      let index = 0;
      let reader;
      const body = new ReadableStream({
        async pull(controller) {
          while (true) {
            if (!reader) {
              if (index >= paths.length) { controller.close(); return; }
              const partUrl = new URL(paths[index++], request.url);
              const part = await env.ASSETS.fetch(new Request(partUrl, { headers: { "Accept-Encoding": "identity" } }));
              if (!part.ok || !part.body) throw new Error("Missing ClubHub build part.");
              reader = part.body.getReader();
            }
            const result = await reader.read();
            if (!result.done) { controller.enqueue(result.value); return; }
            reader.releaseLock();
            reader = null;
          }
        },
        cancel() { return reader?.cancel(); },
      });
      return new Response(body, { headers, encodeBody: "manual" });
    }
    return json({ error: "ClubHub Web build has not been published." }, 404, origin);
  },
};
