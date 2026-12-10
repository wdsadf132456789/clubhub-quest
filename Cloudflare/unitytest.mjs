const origin = "https://clubhub-phone-origin.merkurrrr.com";

function error(message, status) {
  return new Response(message, {
    status,
    headers: { "Content-Type": "text/plain; charset=utf-8", "Cache-Control": "no-store" },
  });
}

export default {
  async fetch(request) {
    const { pathname, search } = new URL(request.url);
    const route = /^\/test\/[0-9]{4}(?:\/(pair|frame|input|manifest\.webmanifest))?$/.exec(pathname);
    if (!route || search) return error("Open a four-digit ClubHub link.", 404);

    const method = route[1] === "pair" || route[1] === "input" ? "POST" : "GET";
    if (request.method !== method) return error("Method not allowed.", 405);

    const headers = new Headers();
    for (const name of ["authorization", "x-clubhub-input"]) {
      const value = request.headers.get(name);
      if (value) headers.set(name, value);
    }

    if (route[1] === "manifest.webmanifest") {
      const room = pathname.slice(0, -"/manifest.webmanifest".length);
      return Response.json({
        name: "ClubHub Phone VR",
        short_name: "ClubHub VR",
        start_url: room,
        scope: "/test/",
        display: "standalone",
        display_override: ["fullscreen", "standalone"],
        background_color: "#090f1a",
        theme_color: "#090f1a",
      }, { headers: { "Content-Type": "application/manifest+json", "Cache-Control": "no-store" } });
    }

    try {
      const upstream = await fetch(origin + pathname, {
        method, headers, redirect: "manual", cache: "no-store",
      });
      if (upstream.status >= 500 || (upstream.status >= 300 && upstream.status < 400)) {
        await upstream.body?.cancel();
        return error("ClubHub host is offline. Start hosting in the desktop app.", 503);
      }
      const responseHeaders = new Headers({ "Cache-Control": "no-store" });
      for (const name of [
        "content-type", "content-security-policy", "referrer-policy",
        "x-content-type-options", "x-clubhub-hint", "x-clubhub-progress",
      ]) {
        const value = upstream.headers.get(name);
        if (value) responseHeaders.set(name, value);
      }
      return new Response(upstream.body, { status: upstream.status, headers: responseHeaders });
    } catch {
      return error("ClubHub host is offline. Start hosting in the desktop app.", 503);
    }
  },
};
