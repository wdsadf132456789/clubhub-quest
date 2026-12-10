mergeInto(LibraryManager.library, {
  ClubHubSetFloatingCamera: function (available) {
    if (window.clubHubWeb) window.clubHubWeb.setFloatingCamera(!!available);
  },
  ClubHubCopyFloatingFrame: function (texture, width, height) {
    var state = window.clubHubWeb;
    if (!state || !state.floatingFrame || !GL.textures[texture]) return;
    var gl = GLctx;
    var previous = gl.getParameter(gl.READ_FRAMEBUFFER_BINDING);
    var framebuffer = gl.createFramebuffer();
    if (!framebuffer) return;
    try {
      gl.bindFramebuffer(gl.READ_FRAMEBUFFER, framebuffer);
      gl.framebufferTexture2D(gl.READ_FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, GL.textures[texture], 0);
      if (gl.checkFramebufferStatus(gl.READ_FRAMEBUFFER) !== gl.FRAMEBUFFER_COMPLETE) return;
      gl.readPixels(0, 0, width, height, gl.RGBA, gl.UNSIGNED_BYTE, state.floatingPixels);
      state.drawFloatingFrame();
    } finally {
      gl.bindFramebuffer(gl.READ_FRAMEBUFFER, previous);
      gl.deleteFramebuffer(framebuffer);
    }
  },
  ClubHubIsRecording: function () {
    return window.clubHubWeb && window.clubHubWeb.isRecording() ? 1 : 0;
  },
  ClubHubToggleRecording: function () {
    if (window.clubHubWeb) window.clubHubWeb.toggleRecording();
  },
  ClubHubReadMotion: function (x, y, z, w) {
    var state = window.clubHubWeb;
    if (!state || !state.motion) return 0;
    HEAPF32[x >> 2] = state.motion[0];
    HEAPF32[y >> 2] = state.motion[1];
    HEAPF32[z >> 2] = state.motion[2];
    HEAPF32[w >> 2] = state.motion[3];
    var recenter = state.recenter;
    state.recenter = false;
    return recenter ? 2 : 1;
  },
  ClubHubSendPose: function (x, y, z, yaw, pitch, roll, scene) {
    if (window.clubHubWeb) window.clubHubWeb.sendPose(x, y, z, yaw, pitch, roll, UTF8ToString(scene));
  },
  ClubHubUpdateGaze: function (label, percent) {
    if (window.clubHubWeb) window.clubHubWeb.updateGaze(UTF8ToString(label), percent);
  },
  ClubHubLeaveRoom: function () {
    if (window.clubHubWeb) window.clubHubWeb.leave();
  },
  ClubHubStartRoomTracker: function () {
    if (window.clubHubWeb && window.clubHubWeb.startRoomTracker) window.clubHubWeb.startRoomTracker();
  },
  ClubHubStopRoomTracker: function () {
    if (window.clubHubWeb && window.clubHubWeb.stopRoomTracker) window.clubHubWeb.stopRoomTracker();
  },
  ClubHubRoomTrackerActive: function () {
    var state = window.clubHubWeb;
    return state && state.roomTrackerState === 2 ? 1 : 0;
  },
  ClubHubReadHandJoints: function (index, output) {
    var hand = window.clubHubWeb && window.clubHubWeb.handJoints && window.clubHubWeb.handJoints[index];
    if (!hand || hand.length !== 21) return 0;
    var bodyRelative = Number.isFinite(hand[0].bx);
    for (var i = 0; i < 21; i++) {
      var offset = (output >> 2) + i * 3;
      HEAPF32[offset] = bodyRelative ? hand[i].bx : hand[i].x;
      HEAPF32[offset + 1] = bodyRelative ? hand[i].by : hand[i].y;
      HEAPF32[offset + 2] = bodyRelative ? hand[i].bz : hand[i].z;
    }
    return bodyRelative ? 2 : 1;
  },
  ClubHubReadRoomTracker: function (x, y) {
    var state = window.clubHubWeb;
    if (!state || !state.roomTrackerState) return -1;
    var hand = state.roomHand;
    if (!hand) return state.roomTrackerState;
    HEAPF32[x >> 2] = hand.x;
    HEAPF32[y >> 2] = hand.y;
    return 3;
  },
  ClubHubJoinTrackedRoom: function (code) {
    if (window.clubHubWeb && window.clubHubWeb.joinTrackedRoom) window.clubHubWeb.joinTrackedRoom(UTF8ToString(code));
  }
});
