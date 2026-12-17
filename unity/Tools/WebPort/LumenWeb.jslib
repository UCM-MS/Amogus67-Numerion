mergeInto(LibraryManager.library, {
  NumerionClassroomPackage: function () {
    var value = '';
    try {
      var code = new URLSearchParams(location.search).get('trieda');
      var room = code && JSON.parse(sessionStorage.getItem('numerion.classroom.live') || 'null');
      value = code ? (room && room.code === code && sessionStorage.getItem('numerion.classroom.lesson') || '') :
        (localStorage.getItem('numerion.classroom.lesson') || '');
    } catch (ignored) {}
    if (value.length > 1398104) value = 'invalid-size';
    var pointer = _malloc(lengthBytesUTF8(value) + 1);
    stringToUTF8(value, pointer, lengthBytesUTF8(value) + 1);
    return pointer;
  },
  NumerionClassroomLiveSession: function () {
    var value = '';
    try {
      var code = new URLSearchParams(location.search).get('trieda');
      var item = sessionStorage.getItem('numerion.classroom.live') || '';
      if (code && item.length < 16384 && JSON.parse(item).code === code) value = item;
    } catch (ignored) {}
    var size = lengthBytesUTF8(value) + 1, pointer = _malloc(size);
    stringToUTF8(value, pointer, size);
    return pointer;
  },
  NumerionGoToClassroom: function () { location.assign('/ucitel.html#ziak'); },
  NumerionLeaveClassroom: function () {
    try {
      sessionStorage.removeItem('numerion.classroom.live');
      sessionStorage.removeItem('numerion.classroom.lesson');
      var url = new URL(location.href); url.searchParams.delete('trieda'); url.searchParams.delete('ucivo');
      history.replaceState(history.state, '', url);
    } catch (ignored) {}
  },
  LumenWebReady: function (detailPointer) {
    var detail = JSON.parse(UTF8ToString(detailPointer));
    window.lumenUnityReady = detail;
    window.dispatchEvent(new CustomEvent('lumen-unity-ready', { detail: detail }));
  },

  NumerionDownloadStudyResult: function (filenamePointer, jsonPointer) {
    var link = document.createElement('a');
    if (!('download' in link) || !window.URL || !window.Blob) return 0;
    var url;
    try {
      url = URL.createObjectURL(new Blob([UTF8ToString(jsonPointer)], { type: 'application/json;charset=utf-8' }));
      link.href = url;
      link.download = UTF8ToString(filenamePointer);
      link.style.display = 'none';
      document.body.appendChild(link);
      link.click();
      return 1;
    } catch (error) {
      return 0;
    } finally {
      link.remove();
      if (url) window.setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
    }
  }
});
