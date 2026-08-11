mergeInto(LibraryManager.library, {
  WebGLMicrophoneIsSupported: function () {
    return typeof navigator !== "undefined" && navigator.mediaDevices && navigator.mediaDevices.getUserMedia ? 1 : 0;
  },

  WebGLMicrophoneStart: function (lengthSec, sampleRate) {
    var previous = window.__unityWebGLMicrophone;
    if (previous && previous.stop) previous.stop();

    var state = {
      chunks: [],
      count: 0,
      latest: new Float32Array(0),
      maxSamples: Math.max(1, lengthSec * sampleRate),
      error: 0,
      stream: null,
      context: null,
      source: null,
      processor: null,
      silentGain: null
    };

    state.stop = function () {
      if (state.processor) state.processor.disconnect();
      if (state.source) state.source.disconnect();
      if (state.silentGain) state.silentGain.disconnect();
      if (state.stream) state.stream.getTracks().forEach(function (track) { track.stop(); });
      if (state.context && state.context.state !== "closed") state.context.close();
    };

    window.__unityWebGLMicrophone = state;

    if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
      state.error = 1;
      return;
    }

    navigator.mediaDevices.getUserMedia({
      audio: { echoCancellation: false, noiseSuppression: false, autoGainControl: false }
    }).then(function (stream) {
      var AudioContext = window.AudioContext || window.webkitAudioContext;
      state.stream = stream;
      state.context = new AudioContext({ sampleRate: sampleRate });
      state.source = state.context.createMediaStreamSource(stream);

      // ponytail: one-file ScriptProcessor is enough for a 3-second clip; use AudioWorklet if recordings become long.
      state.processor = state.context.createScriptProcessor(2048, 1, 1);
      state.silentGain = state.context.createGain();
      state.silentGain.gain.value = 0;
      state.processor.onaudioprocess = function (event) {
        if (state.count >= state.maxSamples) return;
        var input = event.inputBuffer.getChannelData(0);
        var remaining = state.maxSamples - state.count;
        var copy = new Float32Array(Math.min(input.length, remaining));
        copy.set(input.subarray(0, copy.length));
        state.chunks.push(copy);
        state.latest = copy;
        state.count += copy.length;
      };
      state.source.connect(state.processor);
      state.processor.connect(state.silentGain);
      state.silentGain.connect(state.context.destination);
      state.context.resume();
    }).catch(function (error) {
      state.error = error && (error.name === "NotAllowedError" || error.name === "SecurityError") ? 2 : 3;
      state.stop();
    });
  },

  WebGLMicrophoneGetPosition: function () {
    var state = window.__unityWebGLMicrophone;
    return state ? state.count : 0;
  },

  WebGLMicrophoneGetError: function () {
    var state = window.__unityWebGLMicrophone;
    return state ? state.error : 0;
  },

  WebGLMicrophoneReadLatest: function (destination, length) {
    var state = window.__unityWebGLMicrophone;
    if (!state) return 0;
    var source = state.latest;
    var count = Math.min(length, source.length);
    var offset = source.length - count;
    for (var i = 0; i < count; i++) HEAPF32[(destination >> 2) + i] = source[offset + i];
    return count;
  },

  WebGLMicrophoneReadAll: function (destination, length) {
    var state = window.__unityWebGLMicrophone;
    if (!state) return 0;
    var written = 0;
    for (var chunkIndex = 0; chunkIndex < state.chunks.length && written < length; chunkIndex++) {
      var chunk = state.chunks[chunkIndex];
      var count = Math.min(chunk.length, length - written);
      for (var i = 0; i < count; i++) HEAPF32[(destination >> 2) + written + i] = chunk[i];
      written += count;
    }
    return written;
  },

  WebGLMicrophoneStop: function () {
    var state = window.__unityWebGLMicrophone;
    if (state && state.stop) state.stop();
  }
});
