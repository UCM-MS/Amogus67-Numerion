mergeInto(LibraryManager.library, {
  $NumerionRoomSockets: {
    connections: {},
    nextId: 1,
    close: function (connection) {
      connection.state = 3;
      try { connection.socket.close(); } catch (_) {}
    }
  },

  NumerionSocketOpen__deps: ['$NumerionRoomSockets', '$UTF8ToString', '$lengthBytesUTF8'],
  NumerionSocketOpen: function (urlPointer) {
    var socket;
    try { socket = new WebSocket(UTF8ToString(urlPointer)); }
    catch (_) { return 0; }

    var connections = NumerionRoomSockets.connections;
    var id = NumerionRoomSockets.nextId++;
    var connection = {socket: socket, state: 0, incoming: [], incomingBytes: 0};
    connections[id] = connection;

    socket.onopen = function () {
      if (connections[id] === connection && connection.state === 0) connection.state = 1;
    };
    socket.onmessage = function (event) {
      if (connections[id] !== connection || connection.state !== 1) return;
      var text = event.data;
      var bytes = typeof text === 'string' && text.length <= 131072 ? lengthBytesUTF8(text) : 0;
      if (bytes === 0 || bytes > 131072 || connection.incoming.length >= 32 ||
          connection.incomingBytes + bytes > 524288) {
        NumerionRoomSockets.close(connection);
        return;
      }
      connection.incoming.push({text: text, bytes: bytes});
      connection.incomingBytes += bytes;
    };
    socket.onerror = function () {
      if (connections[id] === connection) NumerionRoomSockets.close(connection);
    };
    socket.onclose = function () {
      if (connections[id] === connection) connection.state = 3;
    };
    return id;
  },

  NumerionSocketState__deps: ['$NumerionRoomSockets'],
  NumerionSocketState: function (id) {
    var connection = NumerionRoomSockets.connections[id];
    if (!connection || connection.socket.readyState >= 2) return 3;
    return connection.state;
  },

  NumerionSocketRead__deps: ['$NumerionRoomSockets', '$stringToUTF8'],
  NumerionSocketRead: function (id, destination, capacity) {
    var connection = NumerionRoomSockets.connections[id];
    if (!connection || !connection.incoming.length) return 0;
    var message = connection.incoming[0];
    if (message.bytes >= capacity) {
      NumerionRoomSockets.close(connection);
      return 0;
    }
    connection.incoming.shift();
    connection.incomingBytes -= message.bytes;
    stringToUTF8(message.text, destination, capacity);
    return message.bytes;
  },

  NumerionSocketSend__deps: ['$NumerionRoomSockets', '$UTF8ToString', '$lengthBytesUTF8'],
  NumerionSocketSend: function (id, messagePointer) {
    var connection = NumerionRoomSockets.connections[id];
    if (!connection || connection.state !== 1 || connection.socket.readyState !== 1) return 0;
    var message = UTF8ToString(messagePointer);
    var bytes = lengthBytesUTF8(message);
    if (bytes === 0 || bytes > 8192 || connection.socket.bufferedAmount + bytes > 65536) return 0;
    try { connection.socket.send(message); return 1; }
    catch (_) { NumerionRoomSockets.close(connection); return 0; }
  },

  NumerionSocketDispose__deps: ['$NumerionRoomSockets'],
  NumerionSocketDispose: function (id) {
    var connection = NumerionRoomSockets.connections[id];
    if (!connection) return;
    delete NumerionRoomSockets.connections[id];
    var socket = connection.socket;
    socket.onopen = socket.onmessage = socket.onerror = socket.onclose = null;
    connection.incoming.length = 0;
    connection.incomingBytes = 0;
    NumerionRoomSockets.close(connection);
  }
});
