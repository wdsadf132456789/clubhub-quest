const PAGE = String.raw`<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">
  <meta name="theme-color" content="#101521">
  <title>ClubHub Camera VR</title>
  <style>
    * { box-sizing: border-box }
    html, body { width: 100%; height: 100%; margin: 0; overflow: hidden; background: #101521; color: #fff; font: 15px system-ui, sans-serif }
    #view { display: flex; width: 100%; height: 100%; align-items: center; justify-content: center }
    .eye { width: 50%; height: 100%; position: relative; overflow: hidden; background: #080b10; border-right: 1px solid #253044 }
    video, canvas { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: cover; transform: scaleX(-1) }
    canvas { transform: none; pointer-events: none }
    #controls { position: fixed; z-index: 3; left: 50%; bottom: max(12px, env(safe-area-inset-bottom)); transform: translateX(-50%); display: flex; flex-wrap: wrap; justify-content: center; gap: 8px; width: min(96vw, 600px); padding: 12px; border: 1px solid #4b5c75; border-radius: 16px; background: #101521eF }
    button { border: 0; border-radius: 10px; padding: 10px 14px; color: #101521; background: #84e2c4; font: inherit; font-weight: 700 }
    button:disabled { opacity: .5 }
    #trackerProgress { width: min(100%, 12rem); height: 6px; align-self: center; accent-color: #84e2c4 }
    #status { width: 100%; margin: 0; text-align: center; font-size: 13px }
    #reticle { position: fixed; z-index: 2; left: 50%; top: 50%; width: 12px; height: 12px; transform: translate(-50%,-50%); border: 2px solid #fff; border-radius: 50%; box-shadow: 0 0 4px #000 }
    @media (orientation: portrait) { #controls::before { content: 'Turn your phone sideways for the viewer'; width: 100%; text-align: center; font-size: 13px } }
  </style>
</head>
<body>
  <main id="view" aria-label="Split camera preview">
    <div class="eye"><video id="leftVideo" autoplay muted playsinline></video><canvas></canvas></div>
    <div class="eye"><video id="rightVideo" autoplay muted playsinline></video><canvas></canvas></div>
  </main>
  <div id="reticle" aria-hidden="true"></div>
  <nav id="controls">
    <button id="cameraButton">Start camera</button>
    <button id="handsButton" disabled>Start hand tracking</button>
    <button id="fullButton">Fullscreen</button>
    <progress id="trackerProgress" aria-label="Loading MediaPipe hand tracker" hidden></progress>
    <p id="status" role="status">Camera stays on this device. Both eyes show the same image, so there is no stereo depth.</p>
  </nav>
  <script type="module">
    const videos = [...document.querySelectorAll('video')];
    const canvases = [...document.querySelectorAll('canvas')];
    const status = document.querySelector('#status');
    const cameraButton = document.querySelector('#cameraButton');
    const handsButton = document.querySelector('#handsButton');
    const trackerProgress = document.querySelector('#trackerProgress');
    let stream;
    let detector;
    let lastDetection = 0;
    let detecting = false;
    let trackedHands = [];

    cameraButton.addEventListener('click', async () => {
      try {
        if (!navigator.mediaDevices?.getUserMedia) throw new Error('Camera access needs HTTPS (or localhost).');
        stream = await navigator.mediaDevices.getUserMedia({ audio: false, video: { facingMode: 'environment', width: { ideal: 640 }, height: { ideal: 480 }, frameRate: { ideal: 30, max: 30 } } });
        for (const video of videos) { video.srcObject = stream; await video.play(); }
        cameraButton.disabled = true;
        handsButton.disabled = false;
        status.textContent = 'Camera running. Hand tracking is optional and loads its model from the web.';
        requestAnimationFrame(drawLoop);
      } catch (error) { status.textContent = error.message || 'Could not start the camera. Check browser permission.'; }
    });

    handsButton.addEventListener('click', async () => {
      handsButton.disabled = true;
      trackerProgress.hidden = false;
      status.textContent = 'Downloading MediaPipe…';
      let stage = 'downloading hand-tracking library';
      try {
        const { FilesetResolver, HandLandmarker } = await import(location.origin + '/mediapipe/npm/@mediapipe/tasks-vision@1.3.0/vision_bundle.mjs');
        stage = 'starting MediaPipe runtime';
        status.textContent = 'Starting MediaPipe…';
        const vision = await FilesetResolver.forVisionTasks(location.origin + '/mediapipe/wasm');
        const options = {
          baseOptions: { modelAssetPath: location.origin + '/mediapipe/hand_landmarker.task' },
          runningMode: 'VIDEO', numHands: 2, minHandDetectionConfidence: 0.55, minHandPresenceConfidence: 0.5, minTrackingConfidence: 0.5
        };
        stage = 'loading hand model';
        status.textContent = 'Loading the hand model…';
        try { detector = await HandLandmarker.createFromOptions(vision, { ...options, baseOptions: { ...options.baseOptions, delegate: 'GPU' } }); }
        catch (gpuError) {
          try { detector = await HandLandmarker.createFromOptions(vision, options); }
          catch (cpuError) { throw new Error('GPU: ' + gpuError.message + ' | CPU: ' + cpuError.message); }
        }
        detecting = true;
        handsButton.textContent = 'Hand tracking on';
        status.textContent = 'Show one or both hands to the camera. Tracking runs on this phone.';
      } catch (error) {
        handsButton.disabled = false;
        status.textContent = 'Tracker failed while ' + stage + ': ' + String(error.message || error).slice(0, 220);
        console.error(error);
      } finally {
        trackerProgress.hidden = true;
      }
    });

    document.querySelector('#fullButton').addEventListener('click', async () => {
      try { await (document.documentElement.requestFullscreen?.() || document.documentElement.webkitRequestFullscreen?.()); }
      catch { status.textContent = 'This browser does not allow fullscreen here. Add the page to the Home Screen to hide browser bars.'; }
    });

    function resizeCanvas(canvas) {
      const rect = canvas.getBoundingClientRect();
      const width = Math.max(1, Math.floor(rect.width));
      const height = Math.max(1, Math.floor(rect.height));
      if (canvas.width !== width || canvas.height !== height) { canvas.width = width; canvas.height = height; }
      return { width, height };
    }

    function drawLoop(now) {
      if (detecting && detector && now - lastDetection >= 66 && videos[0].readyState >= 2) {
        lastDetection = now;
        trackedHands = detector.detectForVideo(videos[0], now).landmarks || [];
      }
      for (let i = 0; i < canvases.length; i++) {
        const canvas = canvases[i];
        const { width, height } = resizeCanvas(canvas);
        const ctx = canvas.getContext('2d');
        ctx.clearRect(0, 0, width, height);
        if (!detecting || !detector) continue;
        for (const hand of trackedHands) {
          ctx.strokeStyle = '#78ffd0'; ctx.fillStyle = '#fff'; ctx.lineWidth = 2.5;
          for (const [a, b] of [[0,1],[1,2],[2,3],[3,4],[0,5],[5,6],[6,7],[7,8],[5,9],[9,10],[10,11],[11,12],[9,13],[13,14],[14,15],[15,16],[13,17],[17,18],[18,19],[19,20],[0,17]]) {
            ctx.beginPath(); ctx.moveTo((1 - hand[a].x) * width, hand[a].y * height); ctx.lineTo((1 - hand[b].x) * width, hand[b].y * height); ctx.stroke();
          }
          for (const point of hand) { ctx.beginPath(); ctx.arc((1 - point.x) * width, point.y * height, 3, 0, Math.PI * 2); ctx.fill(); }
        }
      }
      requestAnimationFrame(drawLoop);
    }

    addEventListener('pagehide', () => { stream?.getTracks().forEach(track => track.stop()); detector?.close(); });
  </script>
</body>
</html>
`;
const PACKAGE_PREFIX = '/mediapipe/npm/';
const UPSTREAM_PACKAGE = 'https://cdn.jsdelivr.net/npm/';
const VISION_PACKAGE = '@mediapipe/tasks-vision@1.3.0/';

async function dependency(request, url, ctx) {
  const path = url.pathname;
  let upstream;
  if (path.startsWith(PACKAGE_PREFIX)) {
    const asset = path.slice(PACKAGE_PREFIX.length);
    if (!asset.startsWith(VISION_PACKAGE) || asset.includes('..')) return new Response('Not found', { status: 404 });
    upstream = UPSTREAM_PACKAGE + asset;
  } else if (path.startsWith('/mediapipe/wasm/')) {
    const asset = path.slice('/mediapipe/wasm/'.length).replace(/^\/+/, '');
    if (!/^[a-zA-Z0-9._-]+$/.test(asset)) return new Response('Not found', { status: 404 });
    upstream = UPSTREAM_PACKAGE + VISION_PACKAGE + 'wasm/' + asset;
  } else if (path === '/mediapipe/hand_landmarker.task') {
    upstream = 'https://storage.googleapis.com/mediapipe-models/hand_landmarker/hand_landmarker/float16/1/hand_landmarker.task';
  } else {
    return new Response('Not found', { status: 404 });
  }

  const cached = request.method === 'GET' ? await caches.default.match(request) : null;
  if (cached) return cached;
  let upstreamResponse;
  try { upstreamResponse = await fetch(new Request(upstream, request)); }
  catch { return new Response('Could not fetch hand-tracking dependency.', { status: 502 }); }
  if (!upstreamResponse.ok) return new Response('Hand-tracking dependency unavailable.', { status: 502 });

  const headers = new Headers(upstreamResponse.headers);
  headers.set('Cache-Control', 'public, max-age=86400');
  let body = upstreamResponse.body;
  if (path.endsWith('/+esm')) {
    let source = await upstreamResponse.text();
    source = source.replaceAll(UPSTREAM_PACKAGE, url.origin + PACKAGE_PREFIX);
    headers.set('Content-Type', 'application/javascript; charset=utf-8');
    headers.delete('Content-Encoding');
    headers.delete('Content-Length');
    body = source;
  }
  const response = new Response(body, { status: upstreamResponse.status, headers });
  if (request.method === 'GET') ctx.waitUntil(caches.default.put(request, response.clone()).catch(() => {}));
  return response;
}

export default {
  async fetch(request, env, ctx) {
    const url = new URL(request.url);
    if (url.pathname.startsWith('/mediapipe/')) return dependency(request, url, ctx);
    if (url.pathname !== '/' && url.pathname !== '/camera-vr.html') {
      return new Response('Not found', { status: 404 });
    }
    if (request.method !== 'GET' && request.method !== 'HEAD') {
      return new Response('Method not allowed', { status: 405, headers: { Allow: 'GET, HEAD' } });
    }
    return new Response(request.method === 'HEAD' ? null : PAGE, {
      headers: {
        'Content-Type': 'text/html; charset=utf-8',
        'Cache-Control': 'public, max-age=300',
        'X-Content-Type-Options': 'nosniff',
        'Referrer-Policy': 'strict-origin-when-cross-origin',
        'Permissions-Policy': 'camera=(self)',
        'Cross-Origin-Opener-Policy': 'same-origin',
        'Cross-Origin-Embedder-Policy': 'require-corp',
      },
    });
  },
};
