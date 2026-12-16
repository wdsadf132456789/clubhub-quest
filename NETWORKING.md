# Quest and browser rooms

ClubHub already has two room systems. Four-digit codes belong to the browser's GameHub, so the standalone headset should use that same service. This does not start a Unity Relay session, join a LAN server or require a new Unity Cloud project.

## Compatibility

- `ProjectSettings/ProjectVersion.txt` specifies `m_EditorVersion: 6000.6.12f1`. The desktop path uses `"com.unity.netcode.gameobjects": "2.14.0"` in `Packages/manifest.json` and `"com.unity.transport"` version `"6.6.0"` in `Packages/packages-lock.json`. Its separate `ClubHubRooms.cs` uses `network = root.AddComponent<NetworkManager>();`. LAN and Unity Services rooms keep their own identity and prop ownership rules.
- In `Cloudflare/gamehub.mjs`, `pathname === "/api/rooms"` allocates a four-character numeric string. `const id = crypto.randomUUID();` assigns a fresh identity per connection. The room worker persists the last accepted pose for late joiners. `if (peers.length >= 8)` limits the room to eight clients. The creator can leave without shutting down the room. Codes accept new connections for six hours. Treat them as invitations anyone with the code can use.
- `Assets/WebGLTemplates/ClubHub/index.html` defines the HTTPS origin and `'/api/rooms/' + code + '/socket'`. The browser bridge in `Assets/ClubHub/Scripts/ClubHubWebClient.cs` uses `nextPose = Time.unscaledTime + .067f;`. The server validates map names, coordinates and angles and overwrites client IDs. The Quest client uses this protocol directly. NGO prefabs, host election and simulation rollback do not participate in this path.
- Budget for seven remote players, around 15 updates per second each, up to 1,536 bytes per Quest pose. Movement is immediate locally. Remote visual poses interpolate in the same scene only. Each player owns their pose. Scene travel preserves the connection. The browser protocol has no shared physics, item ownership, drawing, voice, or gameplay authority for the playground. 

## Connection checks

An initial Unity Editor probe against GameHub returned `HTTP Created 4 digits=True welcome=True count=True`. This checked TLS, creation and WebSocket admission without starting an NGO server.

The published WebGL game and the Quest client in Unity Editor connected to the same live worker in separate processes on 14 December 2026. A Chrome test first failed on a negative coordinate in the test expression, then timed out while driving the keyboard. The completed run supplied a known position through the WebGL game's own pose sender. The test read the remote transform after refreshing its pose. It did not measure smoothing or confirm WASD input.

- Chrome received the Quest pose `[2.35, 1.58, -3.02, 12, 44, 7]` in DormRoom. The Editor reported `Web moved to (1.25, 1.66, -3.30) Quest saw (1.25, 1.66, -3.30)`.
- After a simulated map change, Chrome reported `Quest entered ClubCenter [ -2.15, 1.53, 3.54, 3, 120, 350 ]`. The Editor reported `Hide map mismatch=True`.
- Chrome then created another room. The Editor reported `Keypad joins browser=True`, `Creator left, guest removed=True` and `Quest stays online=True`. The browser harness reported `CROSSPLAY PASS`.

## Quest relay update

The active endpoint is https://clubhub-gamehub.merku.workers.dev. The welcome packet advertises avatarV1. The browser continues to use basic poses. Updated headsets send a local display name, outfit, hands and optionally one preplaced prop (IDs 1–5). Held props use kinematic replicas. Releases relay velocity once and resume local simulation. First received active hold wins at the relay. Simultaneous grabs can still disagree locally. No authoritative physics or persistent world state is provided. Lane bests merge by maximum among present players. Room codes are invitations and display names are unverified.

Quest headsets also relay microphone voice through the same room socket. Settings → Voice cycles **Off**, **Listen only** and **Mic on**; the first microphone mode requests Android `RECORD_AUDIO`. Speech is encoded as 16 kHz mono G.711 μ-law in 50 ms binary frames, which the worker rate-limits and relays with the sender's 36-byte connection ID prefix. The client ignores binary frames in the browser, and only sends voice after the active speech threshold. Remote avatars animate a mouth overlay from the received audio level and play the voice through a streaming audio buffer. Voice is only for the active GameHub room, and all updated Quest clients in the room hear each other.

Run `node Cloudflare/check-room.mjs` with Node 26 for a live two-client test. This creates a temporary four-digit room. The test passed for controller data, outfit, name, prop hold conflict, release, best scores, browser-compatible poses, scene changes and disconnect. Headset gameplay, eight-player load and reconnection after sleep remain unverified.
