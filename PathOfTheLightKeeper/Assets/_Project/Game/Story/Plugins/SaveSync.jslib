// In the web demo the save lives in the browser (IndexedDB, behind Unity's /idbfs folder).
// Writing the file only changes Unity's copy in memory; this pushes it to IndexedDB so it survives closing the tab.
mergeInto(LibraryManager.library, {
  LightKeeperSyncSave: function () {
    FS.syncfs(false, function (err) { if (err) console.warn("Light Keeper: couldn't store the save: " + err); });
  }
});
