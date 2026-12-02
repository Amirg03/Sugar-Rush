mergeInto(LibraryManager.library, {
  SugarSyncPhotos: function() { FS.syncfs(false, function(error) { if (error) console.error(error); }); },
  SugarPickPhoto: function(receiver) {
    var name = UTF8ToString(receiver);
    var input = document.createElement('input');
    input.type = 'file';
    input.accept = 'image/jpeg,image/png';
    input.onchange = function() {
      var file = input.files[0];
      if (!file) return;
      if (file.size > 16*1024*1024) { SendMessage(name, 'Receive', '!size'); return; }
      var reader = new FileReader();
      reader.onerror = function() { SendMessage(name, 'Receive', '!read'); };
      reader.onload = function() {
        var path = '/tmp/' + name + '.photo';
        FS.writeFile(path, new Uint8Array(reader.result));
        SendMessage(name, 'Receive', path);
      };
      reader.readAsArrayBuffer(file);
    };
    input.click();
  }
});
