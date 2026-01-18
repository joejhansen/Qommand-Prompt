# Qommand Palette

A Caves of Qud mod

![Preview image of the command palette](./assets/images/README_img.png)

## Description

Adds a command palette to the game for when you can't remember a keybind or you can't bother hunting through a menu.

Open in-game with `ctrl+i` by default, or rebind by going to the keybinds menu under 'Qommand Palette'.

## Implementation

This mod gets it's entry point through a custom command in Commands.xml, which is then listened to through a Harmony Transpiler patch to XRL.Core.XRLCore.PlayerTurn().

For the UI element, this mod uses a custom implementation of XRL.UI.Popup.WaitNewPopupMessage() and Qud.UI.PopupMessage.ShowPopup(). 

A Harmony Prefix Patch was also applied to the Update(), SetSelected(), and selectedOption set methods of QudBaseMenuController<QudMenuItem, SelectableTextMenuItem> in order to fix bugged behavior when a text input field and menu items appear at the same time.

## Bug Reports

If you spot a bug, you can make an issue, or preferably [contact me through Steam](https://steamcommunity.com/id/varocity/).