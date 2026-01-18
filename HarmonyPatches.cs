using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using Qud.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static Qud.UI.QudBaseMenuController;

// DONE: all menu elements are highlight-able
// DONE: patch Update() for the up and down arrow cases to fix incorrect wrapping
// DONE: fix selected menu item outputting item directly below
// DONE: make all of these exit if it doesn't detect it's from this mod
// DONE: make window readjust size as menu items come and go, add this to onValueChanged handler of inputField
// DONE: add the ability names in the ability menu, look at PlayerTurn for that
// DONE: figure out how to justifyContent: space-between the text on the QudMenuItem.
// TODO: make wait and move menu accessible
// TODO: refine search to exclude \xFF char and keybinds, also make contains > 0 same priority as distance == 0
[HarmonyPatch(typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>), "Update")]
public class UpdatePatch
{
    public static bool Prefix(object __instance)
    {

        var controller = __instance as QudTextMenuController;
        if (controller == null) return true;
        if (controller.inputFields.Count == 0 || controller.menuData.Count == 0) return true;
        if (ControlManager.isCommandDown("Page Up")) return true;
        if (ControlManager.isCommandDown("Page Down")) return true;
        if (controller.bottomContextOptions.Count > 0 && ControlManager.isCommandDown("Navigate Left")) return true;
        if (controller.bottomContextOptions.Count > 0 && ControlManager.isCommandDown("Navigate Right")) return true;

        var menuItemsField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
            .GetField("menuItems", BindingFlags.NonPublic | BindingFlags.Instance);

        if (menuItemsField == null)
        {
            //XRL.Messages.MessageQueue.AddPlayerMessage($"[UPDATE PATCH] menuItemsField is null!");
            return true;
        }

        var menuItems = (List<SelectableTextMenuItem>)menuItemsField.GetValue(__instance);

        if (menuItems == null)
        {
            menuItems = new List<SelectableTextMenuItem>();
        }

        if (controller.menuData == null)
        {
            controller.menuData = new List<QudMenuItem>();
        }

        if ((!controller.forceEditorRebuild && !UnityEngine.Application.isPlaying) || !controller.isCurrentWindow())
        {
            return false;
        }

        if (controller.forceEditorRebuild)
        {
            menuItems.Clear();
        }

        controller.forceEditorRebuild = false;
        controller.UpdateButtonLayout();
        if (!UnityEngine.Application.isPlaying || !controller.isCurrentWindow())
        {
            return false;
        }
        if (ControlManager.isCommandDown("Navigate Up"))
        {
            controller.lastEventSource = MenuEventPipeline.KeyboardOrJoystick;
            int newOptionIndex = Math.Min(controller.selectedOption - 1, controller.optionsCount - 1);
            if (controller.selectedOption == 0) // if going up from the input
            {
                if (controller.menuData.Count > 0) controller.selectedOption = Math.Max(0, controller.optionsCount - 1 - controller.bottomContextOptions.Count);
                else controller.selectedOption = Math.Max(0, controller.optionsCount - 1);
            }
            else if (controller.menuData.Count > 0 && controller.selectedOption <= controller.menuData.Count) // if going up from the menu Data
            {
                if (controller.selectedOption == 1)
                { // if all the way at the top, go to the menu buttons
                    controller.selectedOption = controller.optionsCount - 1;
                }
                else
                {
                    controller.selectedOption = newOptionIndex;
                }
            }
            else // if going up from the bottom buttons
            {
                if (controller.selectedOption == controller.optionsCount - controller.bottomContextOptions.Count)
                {
                    controller.selectedOption = 0;
                }
                else
                {
                    controller.selectedOption = newOptionIndex;
                }
            }
        }

        if (ControlManager.isCommandDown("Navigate Down"))
        {
            controller.lastEventSource = MenuEventPipeline.KeyboardOrJoystick;
            int newOptionIndex = Math.Max(0, controller.selectedOption + 1);

            if (controller.selectedOption == 0) // if going down from the input
            {
                //if (controller.menuData.Count > 0) controller.selectedOption = Math.Max(0, controller.optionsCount - 1 - controller.bottomContextOptions.Count);
                controller.selectedOption = Math.Max(0, controller.optionsCount - controller.bottomContextOptions.Count);
            }
            else if (controller.menuData.Count > 0 && controller.selectedOption <= controller.menuData.Count) // if going down from the menu Data
            {
                if (controller.selectedOption == controller.menuData.Count)
                { // if all the way at the top, go to the menu buttons
                    controller.selectedOption = 0;
                }
                else
                {
                    controller.selectedOption = newOptionIndex;
                }
            }
            else // if going up from the bottom buttons
            {
                if (controller.selectedOption == controller.optionsCount - 1)
                {
                    controller.selectedOption = controller.inputFields.Count;
                }
                else
                {
                    controller.selectedOption = newOptionIndex;
                }
            }
        }
        if (ControlManager.isCommandDown("Accept"))
        {
            controller.lastEventSource = MenuEventPipeline.KeyboardOrJoystick;
            QudMenuItem? selectedContextButton = controller.GetSelectedContextButton();
            if (selectedContextButton.HasValue)
            {
                QudMenuItem value = selectedContextButton.Value;
                controller.ActivateContextButton(value, controller.lastEventSource);
            }
            else if (controller.selectedOption >= 0 && controller.selectedOption < controller.optionsCount - controller.bottomContextOptions.Count)
            {
                if (controller.selectedOption < controller.inputFields.Count) controller.Activate(default, MenuEventPipeline.KeyboardOrJoystick);
                else controller.Activate(controller.menuData[controller.selectedOption - controller.inputFields.Count], MenuEventPipeline.KeyboardOrJoystick);
            }
        }

        controller.CheckKeyInteractions(controller.bottomContextOptions, controller.ActivateContextButton);
        return false;
    }
}
[HarmonyPatch(typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>), "selectedOption", MethodType.Setter)]
public class SelectedOptionSetterPatch
{
    public static bool Prefix(object __instance, int value)
    {
        var controller = __instance as QudTextMenuController;
        if (controller == null) return true;
        if (controller.inputFields.Count == 0 || controller.menuData.Count == 0) return true;

        // Get private fields via reflection
        var _selectedOptionField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
            .GetField("_selectedOption", BindingFlags.NonPublic | BindingFlags.Instance);
        var menuItemsField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
            .GetField("menuItems", BindingFlags.NonPublic | BindingFlags.Instance);
        var menuBottomContextField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
            .GetField("menuBottomContext", BindingFlags.Public | BindingFlags.Instance);
        var optionsCountProperty = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>).GetProperty("optionsCount");

        if (_selectedOptionField == null || menuItemsField == null || menuBottomContextField == null)
        {
            return true;
        }

        int currentSelectedOption = (int)_selectedOptionField.GetValue(__instance);
        var menuItems = (List<SelectableTextMenuItem>)menuItemsField.GetValue(__instance);
        var menuBottomContext = menuBottomContextField.GetValue(__instance) as QudMenuBottomContext;
        //var buttonsProperty = menuBottomContext?.GetType().GetProperty("buttons");
        //var buttons = buttonsProperty?.GetValue(menuBottomContext) as List<SelectableTextMenuItem>;

        // Handle value == -1
        if (value == -1)
        {
            _selectedOptionField.SetValue(__instance, -1);
            return false;
        }

        // No change, early exit
        if (value == currentSelectedOption)
        {
            return false;
        }

        // Clamp to valid range
        int optionsCount = (int)optionsCountProperty.GetValue(__instance);
        int newSelectedOption = Math.Max(0, Math.Min(optionsCount - 1, value));
        _selectedOptionField.SetValue(__instance, newSelectedOption);

        int num = controller.inputFields?.Count ?? 0;
        //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETTER PATCH] Setting selectedOption: value={value}, newSelectedOption={newSelectedOption}, num={num}, menuItems.Count={menuItems.Count}, menuData.Count={controller.menuData?.Count ?? 0}");

        var playClickMethod = __instance.GetType().GetMethod("PlayClick", BindingFlags.NonPublic | BindingFlags.Instance);

        // Handle input fields
        if (newSelectedOption < num)
        {
            playClickMethod?.Invoke(__instance, null);
            controller.inputFields[newSelectedOption].Init();
            controller.inputFields[newSelectedOption].selected = true;
        }
        // Handle menu items
        else if (newSelectedOption < menuItems.Count + num)
        {
            int menuIndex = newSelectedOption - num;

            //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETTER PATCH] Menu item branch: menuIndex={menuIndex}, menuItems.Count={menuItems.Count}, menuData.Count={controller.menuData?.Count ?? 0}");

            if (controller.menuData != null && menuIndex >= 0 && menuIndex < controller.menuData.Count && menuIndex < menuItems.Count)
            {
                menuItems[menuIndex].selected = true;
                playClickMethod?.Invoke(__instance, null);
                controller.selectHandlers.Invoke(controller.menuData[menuIndex]);
            }
        }
        // Handle bottom context buttons
        else
        {
            int buttonIndex = newSelectedOption - menuItems.Count - num;

            if (menuBottomContext.buttons != null && buttonIndex >= 0 && buttonIndex < menuBottomContext.buttons.Count)
            {
                //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETTER PATCH] Settings button index setting buttons[{buttonIndex}].selected = true");
                playClickMethod?.Invoke(__instance, null);
                menuBottomContext.buttons[buttonIndex].selected = true;
            }
            //else { if (menuBottomContext.buttons == null) XRL.Messages.MessageQueue.AddPlayerMessage($"[SETTER PATCH] menuBottomContext.buttons is null!"); }
        }

        return false;
    }
}

[HarmonyPatch(typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>), "SetSelected")]
public class SetSelectedPatch
{
    public static bool Prefix(object __instance, ControlledSelectable item, QudBaseMenuController.MenuEventPipeline pipeline)
    {
        try
        {
            var controller = __instance as QudTextMenuController;
            if (controller == null) return true;
            if (controller.inputFields.Count == 0 || controller.menuData.Count == 0) return true;
            var _selectedOptionField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
                .GetField("_selectedOption", BindingFlags.NonPublic | BindingFlags.Instance);
            var menuItemsField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
                .GetField("menuItems", BindingFlags.NonPublic | BindingFlags.Instance);
            var menuBottomContextField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
                .GetField("menuBottomContext", BindingFlags.Public | BindingFlags.Instance);
            var lastEventSourceField = typeof(QudBaseMenuController<QudMenuItem, SelectableTextMenuItem>)
                .GetField("lastEventSource", BindingFlags.NonPublic | BindingFlags.Instance);

            if (_selectedOptionField == null || menuItemsField == null || menuBottomContextField == null)
            {
                //XRL.Messages.MessageQueue.AddPlayerMessage("[SETSELECTED] Failed to get required fields");
                //if (_selectedOptionField == null) XRL.Messages.MessageQueue.AddPlayerMessage("[SETSELECTED] _selectedOptionField is null!");
                //if (menuItemsField == null) XRL.Messages.MessageQueue.AddPlayerMessage("[SETSELECTED] menuItemsField is null!");
                //if (menuBottomContextField == null) XRL.Messages.MessageQueue.AddPlayerMessage("[SETSELECTED] menuBottomContextField is null!");

                return true;
            }

            var menuItems = (List<SelectableTextMenuItem>)menuItemsField.GetValue(__instance);
            if (menuItems == null)
            {
                //XRL.Messages.MessageQueue.AddPlayerMessage("[SETSELECTED] menuItems is null");
                return true;
            }

            var menuBottomContext = menuBottomContextField.GetValue(__instance) as QudMenuBottomContext;
            //var buttonsProperty = menuBottomContext?.GetType().GetProperty("buttons");
            //var buttons = buttonsProperty?.GetValue(menuBottomContext) as List<SelectableTextMenuItem>;

            lastEventSourceField?.SetValue(__instance, pipeline);

            // Check if this is from isCurrentWindow
            var isCurrentWindowField = __instance.GetType().GetField("isCurrentWindow", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
            var isCurrentWindow = isCurrentWindowField?.GetValue(__instance) as Func<bool>;
            if (isCurrentWindow != null && !isCurrentWindow())
            {
                //XRL.Messages.MessageQueue.AddPlayerMessage("[SETSELECTED] Not current window, skipping");
                return false;
            }

            int num = controller.inputFields?.Count ?? 0;
            var playClickMethod = __instance.GetType().GetMethod("PlayClick", BindingFlags.NonPublic | BindingFlags.Instance);

            //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] item={item?.GetType().Name}, num={num}, menuItems.Count={menuItems.Count}, menuData.Count={controller.menuData?.Count ?? 0}");

            // Handle bottom context buttons
            if (menuBottomContext.buttons != null && menuBottomContext.buttons.Contains(item as SelectableTextMenuItem))
            {
                int buttonIndex = menuBottomContext.buttons.IndexOf((SelectableTextMenuItem)item);
                //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] Bottom button path: buttonIndex={buttonIndex}, buttons.Count={menuBottomContext.buttons.Count}");

                if (buttonIndex >= 0 && buttonIndex < menuBottomContext.buttons.Count)
                {
                    playClickMethod?.Invoke(__instance, null);
                    _selectedOptionField.SetValue(__instance, num + menuItems.Count + buttonIndex);
                    return false;
                }
                else
                {
                    //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] Button index out of range: {buttonIndex}");
                    return false;
                }
            }
            else
            {
                //if (menuBottomContext.buttons == null) { XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] menuBottomContext.buttons is null!"); }
                //else
                //{
                //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] item not in buttons?");
                //}
            }

            // Handle regular menu items
            //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] Trying to find item in menuItems (Count={menuItems.Count})");

            int itemIndex = -1;
            try
            {
                itemIndex = menuItems.IndexOf((SelectableTextMenuItem)item);
                //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] IndexOf returned: {itemIndex}");
            }
            catch (Exception ex)
            {
                XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] Error in IndexOf: {ex.Message}");
                return false;
            }

            if (itemIndex < 0)
            {
                //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] Item not found in menuItems");
                return false;
            }

            if (controller.menuData == null)
            {
                //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] menuData is null");
                return false;
            }

            //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] itemIndex={itemIndex}, menuData.Count={controller.menuData.Count}");

            if (itemIndex >= controller.menuData.Count)
            {
                //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] itemIndex {itemIndex} >= menuData.Count {controller.menuData.Count}");
                return false;
            }

            // Set the selected option
            //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] Setting _selectedOption to {num + itemIndex}");
            _selectedOptionField.SetValue(__instance, num + itemIndex);

            // Play click
            //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] Playing click");
            playClickMethod?.Invoke(__instance, null);

            // Invoke handler - THIS IS THE FIX
            //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] Invoking selectHandlers with menuData[{itemIndex}]");
            controller.selectHandlers.Invoke(controller.menuData[itemIndex]);

            //XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] Success!");
            return false;
        }
        catch (Exception ex)
        {
            XRL.Messages.MessageQueue.AddPlayerMessage($"[SETSELECTED] EXCEPTION: {ex.Message}\n{ex.StackTrace}");
            return true; // Fall back to original on error
        }
    }
}