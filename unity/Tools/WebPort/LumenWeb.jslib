mergeInto(LibraryManager.library, {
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
