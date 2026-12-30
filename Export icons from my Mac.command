#!/bin/bash
# Run this on YOUR Mac (Terminal: bash "Export icons from my Mac.command").
# It saves the icons of the apps on that Mac to Desktop/ashikuOS-icons.zip. Nothing is changed or sent anywhere.
OUT="$HOME/Desktop/ashikuOS-icons"; mkdir -p "$OUT"
osascript -l JavaScript - "$OUT" <<'JXA'
ObjC.import('AppKit');
function run(argv) {
  var out = argv[0], fm = $.NSFileManager.defaultManager, ws = $.NSWorkspace.sharedWorkspace, n = 0, px = 512;
  function save(img, name) {
    var rep = $.NSBitmapImageRep.alloc.initWithBitmapDataPlanesPixelsWidePixelsHighBitsPerSampleSamplesPerPixelHasAlphaIsPlanarColorSpaceNameBytesPerRowBitsPerPixel(null, px, px, 8, 4, true, false, $.NSDeviceRGBColorSpace, 0, 0);
    $.NSGraphicsContext.saveGraphicsState;
    $.NSGraphicsContext.setCurrentContext($.NSGraphicsContext.graphicsContextWithBitmapImageRep(rep));
    img.drawInRectFromRectOperationFraction($.NSMakeRect(0, 0, px, px), $.NSMakeRect(0, 0, 0, 0), 2, 1.0);
    $.NSGraphicsContext.restoreGraphicsState;
    if (rep.representationUsingTypeProperties(4, $.NSDictionary.dictionary).writeToFileAtomically(out + '/' + name + '.png', true)) n++;
  }
  ['/System/Applications', '/System/Applications/Utilities', '/Applications', '/Applications/Utilities'].forEach(function (dir) {
    var l = ObjC.deepUnwrap(fm.contentsOfDirectoryAtPathError($(dir), null)) || [];
    l.forEach(function (f) { if (/\.app$/.test(f)) save(ws.iconForFile($(dir + '/' + f)), f.replace(/\.app$/, '')); });
  });
  save(ws.iconForFile($('/System/Library/CoreServices/Finder.app')), 'Finder');
  var r = '/System/Library/CoreServices/CoreTypes.bundle/Contents/Resources/';
  [['TrashIcon', 'Trash'], ['FullTrashIcon', 'Trash Full'], ['GenericFolderIcon', 'Folder']].forEach(function (p) { if (fm.fileExistsAtPath($(r + p[0] + '.icns'))) save($.NSImage.alloc.initWithContentsOfFile($(r + p[0] + '.icns')), p[1]); });
  return n + ' icons saved';
}
JXA
cd "$HOME/Desktop" && rm -f ashikuOS-icons.zip && ditto -c -k --keepParent ashikuOS-icons ashikuOS-icons.zip && echo "Done: Desktop/ashikuOS-icons.zip"
