# Rules for using it well

- **One host per plugin**, created in the constructor and disposed last in `Dispose`. ArsenalUI
  keeps no static state, so a second plugin with its own copy never sees yours.
- **Open the frame scope with `using`** and let it close in the same draw call. ImGui's style
  stack is shared by every plugin; a push that survives the call restyles the next plugin.
- **Window names carry your plugin's id**: `ArsenalWindow` does this for you. For windows of your
  own, use `Title###YourInternalName.id`, because two plugins with the same window name draw into
  one window.
- **Types do not cross plugins.** Each plugin loads its own copy, so an ArsenalUI type passed over
  IPC is a different type on the other side. Pass plain data.
- **Cost.** The gallery, with every component on screen, measured 90 to 108 microseconds per frame
  inside the frame scope at interface scale 1.17. The library allocates nothing per frame on the
  draw path; the theme is read into fields when it changes, not looked up while drawing. The theme
  editor resolves the theme while a value is dragged; that is fine for an editor.
- **Reduced motion** is respected everywhere. Do not add motion of your own that ignores
  `ui.ReducedMotion`.
