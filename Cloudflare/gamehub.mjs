import { DurableObject } from "cloudflare:workers";

const scenes = new Set(["DormRoom", "ClubCenter", "PracticeRoom", "LoungeRoom", "LoftDorm"]);
const roomLifetime = 6 * 60 * 60 * 1000;

function allowedOrigin(origin) {
  return origin === "https://clubhub-gamehub.masd63812.workers.dev" ||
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
      type: "welcome", id, count: peers.length + 1,
      players: peers.map(ws => ws.deserializeAttachment()?.pose).filter(Boolean),
    }));
    this.broadcast({ type: "presence", count: peers.length + 1 }, server);
    return new Response(null, { status: 101, webSocket: client });
  }

  webSocketMessage(ws, message) {
    if (ws.deserializeAttachment()?.role) { ws.close(1000, "Camera pairing removed"); return; }
    if (typeof message !== "string" || message.length > 512) return;
    const player = ws.deserializeAttachment();
    if (!player || Date.now() - player.last < 40) return;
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
    ws.serializeAttachment(player);
    this.broadcast({ type: "pose", pose: player.pose }, ws);
  }

  webSocketClose(ws) {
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
      if (!paths) return env.ASSETS.fetch(request);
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
