// Host gamepad bridge for CampDefence on Xbox (WebView2/UWP).
// The Gamepad API does not reach WebView2 content on Xbox, so the native
// UWP shell polls Windows.Gaming.Input and calls window.__hostGamepad(state)
// at ~60 Hz. This script turns that into a virtual cursor plus synthetic
// mouse/keyboard events on the Godot canvas:
//   Left/right stick : move cursor        A / RT : left click (select/place)
//   B                : right click        X      : middle click
//   Y                : fast cursor toggle LB/RB  : Tab / Shift+Tab (UI focus)
//   D-pad            : fine cursor steps  Menu/View : Escape (pause/cancel)
// Mouse and keyboard keep working natively; WASD/arrows also move the cursor
// and Space/Enter click at the cursor when no button is focused by Godot.
(function () {
  'use strict';
  var B = { MENU: 1, VIEW: 2, A: 4, B: 8, X: 16, Y: 32, DPAD_UP: 64,
            DPAD_DOWN: 128, DPAD_LEFT: 256, DPAD_RIGHT: 512,
            LB: 1024, RB: 2048, LS: 4096, RS: 8192 };
  var pos = { x: innerWidth / 2, y: innerHeight / 2 };
  var prev = 0, prevRt = false, fast = false, last = performance.now();
  var cursor = document.createElement('div');
  cursor.style.cssText = 'position:fixed;width:22px;height:22px;margin:-11px 0 0 -11px;' +
    'border:2.5px solid #ffd23f;border-radius:50%;box-shadow:0 0 0 2px rgba(0,0,0,.45);' +
    'pointer-events:none;z-index:99999;display:none';
  document.addEventListener('DOMContentLoaded', function () { document.body.appendChild(cursor); });

  function canvas() { return document.querySelector('canvas'); }
  function mouse(type, button) {
    var c = canvas(); if (!c) return;
    c.dispatchEvent(new MouseEvent(type, { bubbles: true, cancelable: true,
      clientX: pos.x, clientY: pos.y, button: button || 0,
      buttons: type === 'mousedown' ? (button === 2 ? 2 : 1) : 0 }));
  }
  function key(code, keyName) {
    var c = canvas() || document.body;
    c.dispatchEvent(new KeyboardEvent('keydown', { bubbles: true, code: code, key: keyName }));
    c.dispatchEvent(new KeyboardEvent('keyup', { bubbles: true, code: code, key: keyName }));
  }
  function show() {
    cursor.style.display = 'block';
    cursor.style.left = pos.x + 'px'; cursor.style.top = pos.y + 'px';
  }
  addEventListener('mousemove', function (e) {
    pos.x = e.clientX; pos.y = e.clientY; cursor.style.display = 'none';
  });

  window.__hostGamepad = function (s) {
    var now = performance.now(), dt = Math.min(0.05, (now - last) / 1000); last = now;
    var mx = Math.abs(s.lx) > 0.18 ? s.lx : (Math.abs(s.rx) > 0.18 ? s.rx : 0);
    var my = Math.abs(s.ly) > 0.18 ? -s.ly : (Math.abs(s.ry) > 0.18 ? -s.ry : 0);
    if (s.b & B.DPAD_LEFT) mx -= 0.35;
    if (s.b & B.DPAD_RIGHT) mx += 0.35;
    if (s.b & B.DPAD_UP) my -= 0.35;
    if (s.b & B.DPAD_DOWN) my += 0.35;
    if (mx || my) {
      var speed = 900 * (fast ? 1.9 : 1);
      pos.x = Math.max(0, Math.min(innerWidth, pos.x + mx * speed * dt));
      pos.y = Math.max(0, Math.min(innerHeight, pos.y + my * speed * dt));
      show(); mouse('mousemove', 0);
    }
    function edge(bit) { return (s.b & bit) && !(prev & bit); }
    function release(bit) { return !(s.b & bit) && (prev & bit); }
    if (edge(B.A)) { show(); mouse('mousedown', 0); }
    if (release(B.A)) mouse('mouseup', 0);
    if (edge(B.B)) mouse('mousedown', 2);
    if (release(B.B)) mouse('mouseup', 2);
    if (edge(B.X)) mouse('mousedown', 1);
    if (release(B.X)) mouse('mouseup', 1);
    if (edge(B.Y)) fast = !fast;
    if (edge(B.LB)) key('Tab', 'Tab');
    if (edge(B.RB)) key('Tab', 'Tab');
    if (edge(B.MENU) || edge(B.VIEW)) key('Escape', 'Escape');
    var rt = s.rt > 0.5;
    if (rt && !prevRt) { show(); mouse('mousedown', 0); }
    if (!rt && prevRt) mouse('mouseup', 0);
    prevRt = rt; prev = s.b;
  };
})();
