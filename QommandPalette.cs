using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ConsoleLib.Console;
using Qud.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using XRL;
using XRL.Messages;
using XRL.UI;
using XRL.World;
using XRL.World.Parts;
using XRL.World.Parts.Mutation;

// DONE: all menu elements are highlight-able
// DONE: patch Update() for the up and down arrow cases to fix incorrect wrapping
// DONE: fix selected menu item outputting item directly below
// DONE: make all of these exit if it doesn't detect it's from this mod
// DONE: make window readjust size as menu items come and go, add this to onValueChanged handler of inputField
// DONE: add the ability names in the ability menu, look at PlayerTurn for that
// DONE: figure out how to justifyContent: space-between the text on the QudMenuItem.
// DONE: make wait and move menu accessible
// DONE: refine search to exclude \xFF char and keybinds, also make contains > 0 same priority as distance == 0
// DONE: Make options for if you want - or ~ as a spacer, also requires adding spacers to ability commands
// DONE: Make a preview image for the mod
// TODO: Show status of abilities, cooldown, on/off, charges, etc.
// there's no base charges property, every class that has a charge in-game has its own custom implementation <-- doesn't matter cuz it's natively handled
// usually by doing some math on two different, idiosynchratic properties within itself like (MaxPower - PowerPenalty) as in lightManip
// TODO: Extract fixed functions from patches to member functions of QommandPalette to be less invasive
// p sure I can't do this for the Transpiler, though. Discord suggested an active ability part on the player but that's not what I want.
namespace Varocity_QommandPalette.QommandPalette
{
    internal class QommandPalette
    {
        public static System.Char SPACE = '\xFF';
        public static int MAX_MENU_ITEM_CHARS = 60;
        public static string TITLE_TEXT = "{{W|Qommand Palette}}";
        public static string POPUP_ID = "CommandPalette";

        public static List<string> EXCLUDE_ID = new List<string>() { "Varocity_QommandPalette" };
        public static List<string> EXCLUDE_CATEGORY = new List<string>() { "Debug", "Mouse-specific" };
        public static List<string> INCLUDE_LAYER = new List<string>() { "Adventure", "System", "Basic Move / Attack" };

        public static string CMD_WAIT_MENU = "CmdWaitMenu";
        public static string CMD_MOVE_MENU = "CmdMoveMenu";

        public static int LEVENSHTEIN_THRESHOLD = 2;
        public static int MAX_SEARCH_RESULTS = 10;

        public struct Options
        {
            public string CommandNameColor;
            public string KeybindColor;
            public bool IsPaddingVisible;
            public string PaddingChar;
            public string PaddingColor;
        }
        public static Options GetOptions()
        {
            return new Options()
            {
                CommandNameColor = XRL.UI.Options.GetOption("Option_Varocity_QommandPalette_Command_Name_Color"),
                KeybindColor = XRL.UI.Options.GetOption("Option_Varocity_QommandPalette_Keybind_Color"),
                IsPaddingVisible = XRL.UI.Options.GetOption("Option_Varocity_QommandPalette_Use_Visible_Spacer").EqualsNoCase("Yes"),
                PaddingChar = XRL.UI.Options.GetOption("Option_Varocity_QommandPalette_Visible_Padding_Char"),
                PaddingColor = XRL.UI.Options.GetOption("Option_Varocity_QommandPalette_Visible_Padding_Color"),
            };
        }
        public static string GetQommand()
        {
            string res = WaitNewQommandPalette().Result;
            if (res == CMD_WAIT_MENU) res = WaitMenu(res);
            else if (res == CMD_MOVE_MENU) res = MoveMenu(res);
            return res.IsNullOrEmpty() ? "CmdNone" : res;
        }
        public static string WaitMenu(string cmdString)
        {

            string[] array = new string[7] { "Wait 1 Turn", "Wait N Turns", "Wait 20 Turns", "Wait 100 Turns", "Wait Until Healed", "Wait Until Party Healed", "Wait Until Morning" };
            char[] array2 = new char[array.Length];
            char c = 'a';
            int num = 0;
            for (int num2 = array.Length; num < num2; num++)
            {
                array2[num] = c++;
            }
            switch (Popup.PickOption("Select Wait Style", null, "", "Sounds/UI/ui_notification", array, array2, null, null, null, null, null, 0, 60, 0, -1, AllowEscape: true))
            {
                case 0:
                    cmdString = "CmdWait";
                    break;
                case 1:
                    cmdString = "CmdWaitN";
                    break;
                case 2:
                    cmdString = "CmdWait20";
                    break;
                case 3:
                    cmdString = "CmdWait100";
                    break;
                case 4:
                    cmdString = "CmdWaitUntilHealed";
                    break;
                case 5:
                    cmdString = "CmdWaitUntilPartyHealed";
                    break;
                case 6:
                    cmdString = "CmdWaitUntilMorning";
                    break;
            }
            return cmdString;
        }
        public static string MoveMenu(string cmdString)
        {
            GetMovementCapabilitiesEvent getMovementCapabilitiesEvent = GetMovementCapabilitiesEvent.GetFor(The.Player);
            string[] array3 = getMovementCapabilitiesEvent.Descriptions.ToArray();
            char[] array4 = new char[array3.Length];
            char c2 = 'a';
            int num3 = 0;
            for (int num4 = array3.Length; num3 < num4; num3++)
            {
                array4[num3] = c2++;
            }
            int num5 = Popup.PickOption("Select Move Style", null, "", "Sounds/UI/ui_notification", array3, array4, null, null, null, null, null, 0, 60, 0, -1, AllowEscape: true);
            if (num5 >= 0)
            {
                string text4 = getMovementCapabilitiesEvent.Abilities[num5]?.NotUsableDescription;
                if (text4 != null)
                {
                    Popup.ShowFail(text4);
                }
                else
                {
                    cmdString = getMovementCapabilitiesEvent.Commands[num5];
                }
            }
            return cmdString;

        }
        public struct AbilityInfo
        {
            public int toggledOn;
            public int cooldownTotal;
            public int cooldownRounds;
            //public int charges;
        }
        public static int GetAbilityCooldownRounds(ActivatedAbilityEntry ability)
        {
            int cdr = -1;
            if (!ability.AlwaysAllowToggleOff || !ability.ToggleState || !ability.Toggleable) cdr = ability.CooldownRounds;
            return cdr;
        }
        public static int GetAbilityCooldown(ActivatedAbilityEntry ability)
        {
            int cd = -1;
            if (!ability.AlwaysAllowToggleOff || !ability.ToggleState || !ability.Toggleable) cd = ability.Cooldown;
            return cd;
        }
        public static int GetAbilityCharges(ActivatedAbilityEntry ability)
        {
            int charges = -1;
            IPart someClass = The.Player.GetPart(ability.Class);
            if (someClass == null) return charges;

            switch (ability.Class)
            {
                case "LightManipulation":
                    {
                        LightManipulation lightManip = someClass as LightManipulation;
                        charges = (lightManip.MaxLightRadius - lightManip.RadiusPenalty);
                        break;
                    }
                case "Quills":
                    {
                        Quills quills = someClass as Quills;
                        charges = quills.nQuills;
                        break;
                    }
                default: { break; }
            }
            return charges;
        }
        public static int GetAbilityToggleState(ActivatedAbilityEntry ability)
        {
            int res = ability.Toggleable ? ability.ToggleState ? 1 : 0 : -1;
            switch (ability.Class)
            {
                case "Carapace":
                    {
                        var carapace = (Carapace)The.Player.GetPart(ability.Class);
                        if (carapace == null) break;
                        res = carapace.Tight ? 1 : 0;
                        break;
                    }
            }
            return res;
        }
        public static AbilityInfo GetAbilityInfo(ActivatedAbilityEntry ability)
        {
            return new AbilityInfo
            {
                toggledOn = GetAbilityToggleState(ability),

                cooldownTotal = GetAbilityCooldown(ability),
                cooldownRounds = GetAbilityCooldownRounds(ability),
                //charges = GetAbilityCharges(ability) 
            };
        }
        public static (string, int) GetPrimaryKeybind(GameCommand cmd, char color = 'W')
        {
            string res = "";
            int innerLength = 0;

            if (cmd.keyboardBindings.IsNullOrEmpty()) return (res, innerLength);

            var first = cmd.keyboardBindings.First();
            if (first.Modifier.IsNullOrEmpty()) res = $"[{first.Key}]";
            else res = $"[{first.Modifier}+{first.Key}]";
            innerLength = res.Length;
            res = $"{{{{{color}|{res}}}}}";
            return (res, innerLength);
        }
        public static string GameCommandToString(GameCommand cmd, char textColor = 'Y', char keybindColor = 'W', bool isPaddingVisible = false, char paddingChar = '-', char paddingColor = 'k')
        {

            string res = "";
            string buffer = "";
            if (cmd.DisplayText.IsNullOrEmpty()) return res;
            var (keybindString, keybindLength) = GetPrimaryKeybind(cmd, keybindColor);
            int paddingNeeded = (MAX_MENU_ITEM_CHARS - cmd.DisplayText.Length - keybindLength);
            if (isPaddingVisible) buffer = $"{{{{{paddingColor}|{buffer.PadRight(paddingNeeded, paddingChar)}}}}}";
            else buffer = buffer.PadRight(paddingNeeded, SPACE);
            res = ($"{{{{{textColor}|{cmd.DisplayText}}}}}{buffer}{keybindString}");
            return res;
        }
        public static string PadStringInner(string left, string right, int maxWidth)
        {
            string res = "";
            if (left.Length + right.Length >= maxWidth) { res = left + right; return res; }
            string buffer = "";
            while ((left.Length + buffer.Length + right.Length) < maxWidth)
            {
                buffer += ' ';
            }
            res = left + buffer + right;
            return res;
        }
        public static bool IncludeCommand(GameCommand cmd)
        {
            return !EXCLUDE_ID.Contains(cmd.ID) && !EXCLUDE_CATEGORY.Contains(cmd.Category) && INCLUDE_LAYER.Contains(cmd.Layer);
        }


        public struct QommandPaletteItem
        {
            public QudMenuItem qudMenuItem;
            public object original;
            public string commandName;
            public GameCommand.KeyboardBinding primaryKeybind;
        }
        public static List<QommandPaletteItem> GetAllCommandsToItems(Options options)
        {
            List<QommandPaletteItem> res = CommandBindingManager.CommandsByID
            .ToList()
            .Where(item => IncludeCommand(item.Value))
            .Select(item => new QommandPaletteItem
            {
                original = item.Value,
                commandName = item.Value.DisplayText,
                primaryKeybind = item.Value.keyboardBindings.IsNullOrEmpty() ? null : item.Value.keyboardBindings[0],
                qudMenuItem = new QudMenuItem
                {
                    text = Markup.Transform(GameCommandToString(item.Value, options.CommandNameColor[0], options.KeybindColor[0], options.IsPaddingVisible, options.PaddingChar[0], options.PaddingColor[0])),
                    command = item.Value.ID,
                    hotkey = ""
                }
            })
            .ToList();

            res.AddRange(AbilityManager.PlayerAbilities
                .Select(item =>
                {
                    //item.Enabled?
                    string padding = "";
                    //if (options.IsPaddingVisible) padding = $"{{{{{options.PaddingColor}|{padding.PadRight(MAX_MENU_ITEM_CHARS - item.DisplayName.Length, options.PaddingChar[0])}}}}}";
                    return new QommandPaletteItem
                    {
                        original = item,
                        commandName = item.DisplayName,
                        primaryKeybind = null,
                        qudMenuItem = new QudMenuItem
                        {
                            //text = Markup.Transform($"{{{{{options.CommandNameColor[0]}|{item.DisplayName}}}}}{padding}")
                            text = "Something went wrong getting ability info."
                            ,
                            command = item.Command
                            ,
                            hotkey = ""
                        }
                    };
                }).ToList());
            return res;
        }
        public static string ActivatedAbilityEntryToString(ActivatedAbilityEntry ability, Options options)
        {
            AbilityInfo info = GetAbilityInfo(ability);
            string padding = "";
            string commandNameFormatted = $"{{{{{options.CommandNameColor}|{ability.DisplayName}}}}}";
            //string chargesString = info.charges != -1
            //                            ? $" [Charges: {info.charges}]"
            //                            : "";
            string toggleString = info.toggledOn != -1
                                        ? info.toggledOn == 1
                                            ? " [ON]"
                                            : " [OFF]"
                                        : "";
            string cooldownString = info.cooldownTotal != -1 && info.cooldownRounds > 0 ? $" [Cooldown: {info.cooldownRounds} Turns]" : "";

            int extraElements = (cooldownString.IsNullOrEmpty() ? 0 : 1) + (toggleString.IsNullOrEmpty() ? 0 : 1);
            int amountToPad = MAX_MENU_ITEM_CHARS - ability.DisplayName.Length - cooldownString.Length - toggleString.Length - extraElements; // that last one is for the extra spaces between elements
            string fullFormatted = $"{commandNameFormatted}{toggleString}{cooldownString}{{{{{options.PaddingColor}|{padding.PadRight(amountToPad, options.IsPaddingVisible ? options.PaddingChar[0] : SPACE)}}}}}";
            return fullFormatted;
            //if (cooldownString.IsNullOrEmpty() &&)

            //if (options.IsPaddingVisible) padding = $"{{{{{options.PaddingColor}|{padding.PadRight(MAX_MENU_ITEM_CHARS - ability.DisplayName.Length, options.PaddingChar[0])}}}}}";
        }
        public static List<QudMenuItem> FuzzySearch(List<QommandPaletteItem> data, string input, Options options)
        {
            List<QommandPaletteItem> res = data
                .Select(item => new { Item = item, Distance = LevenshteinDistance(item.commandName.ToLower(), input.ToLower()) })
                .Where(x => x.Distance <= LEVENSHTEIN_THRESHOLD || x.Item.commandName.ToLower().Contains(input.ToLower()))
                .OrderBy(x => x.Distance)
                .Take(MAX_SEARCH_RESULTS)
                .Select(x => x.Item)
                .ToList();

            for (int i = 0; i < res.Count; i++)
            {

                if (res[i].original is ActivatedAbilityEntry entry)
                {
                    var thisEntry = res[i];
                    thisEntry.qudMenuItem.text = ActivatedAbilityEntryToString(entry, options);
                    res[i] = thisEntry; // struct fields can't be mutated because it has no ref class? so we extract above and reassign
                }
            }
            return res.Select(item => item.qudMenuItem).ToList();
        }
        private static int LevenshteinDistance(string source, string target)
        {
            if (string.IsNullOrEmpty(source))
                return string.IsNullOrEmpty((string)target) ? 0 : target.Length;

            if (string.IsNullOrEmpty((string)target))
                return source.Length;

            int[,] distance = new int[source.Length + 1, target.Length + 1];

            for (int i = 0; i <= source.Length; i++)
                distance[i, 0] = i;

            for (int j = 0; j <= target.Length; j++)
                distance[0, j] = j;

            for (int i = 1; i <= source.Length; i++)
            {
                for (int j = 1; j <= target.Length; j++)
                {
                    int cost = (target[j - 1] == source[i - 1]) ? 0 : 1;

                    distance[i, j] = Math.Min(
                        Math.Min(distance[i - 1, j] + 1, distance[i, j - 1] + 1),
                        distance[i - 1, j - 1] + cost);
                }
            }

            return distance[source.Length, target.Length];
        }
        public static List<QudMenuItem> FilterCommands(List<QommandPaletteItem> someCommands, string by, Options options)
        {
            List<QudMenuItem> res = new();
            if (!by.IsNullOrEmpty())
            {
                res = FuzzySearch(someCommands, by, options);
            }
            return res;
        }
        public static void ShowQommandPalette(

            PopupMessage messageWindow,
            Action<QudMenuItem> selectedItemCallback = null,
            Action<QudMenuItem> commandCallback = null,
            Action onHide = null)
        {
            Options options = GetOptions();
            var maxWidth = messageWindow.controller.GetComponent<ContentSizeWithMax>().MaximumPreferredSize.x;
            List<QommandPaletteItem> allPossibleCommands = GetAllCommandsToItems(options);
            List<QudMenuItem> buttons = PopupMessage.CancelButton;
            CancellationToken cancelToken = default(CancellationToken);

            string RestrictChars = "";
            int DefaultSelected = 0;

            if (messageWindow.onHide != null)
            {
                try
                {
                    MetricsManager.LogError("ShowPopup::OnHide wasn't called! Calling it now");
                    messageWindow.onHide();
                    messageWindow.onHide = null;
                }
                catch (Exception x)
                {
                    MetricsManager.LogException("PopupMessage::ShowPopup onHide sanity check", x);
                }
            }

            messageWindow.centringLayoutGroup.enabled = true;
            messageWindow.popupPositionTransform.pivot = new Vector2(0.5f, 0.5f);

            messageWindow.EnforceSuspensionContext();
            messageWindow.PopupID = POPUP_ID;
            messageWindow.cancellationToken = cancelToken;
            messageWindow.onHide = onHide;
            messageWindow.canvasGroup.alpha = 0f;
            messageWindow.transform.SetAsLastSibling();
            messageWindow.gameObject.SetActive(value: true);
            messageWindow.Message.SetText("");
            messageWindow.Message.GetComponent<LayoutElement>().minWidth = 0f;
            messageWindow.commandCallback = commandCallback;
            messageWindow.selectCallback = selectedItemCallback;
            messageWindow.controller.menuData = new();
            messageWindow.controller.bottomContextOptions = buttons;
            messageWindow.WantsSpecificPrompt = null;

            messageWindow.RestrictChars = RestrictChars;
            messageWindow.inputBox.contentType = TMP_InputField.ContentType.Standard;

            messageWindow.TitleContainer.SetActive(value: true);
            messageWindow.Title.SetText(TITLE_TEXT);

            messageWindow.inputBox.gameObject.SetActive(value: true);
            if (!messageWindow.controller.inputFields.Contains(messageWindow.inputBox))
            {
                messageWindow.controller.inputFields.Add(messageWindow.inputBox);
            }

            messageWindow.inputBox.text = "";
            messageWindow.inputBox.onValueChanged.RemoveAllListeners();
            messageWindow.inputBox.onValueChanged.AddListener((string s) =>
            {
                messageWindow.controller.menuData = FilterCommands(allPossibleCommands, s, options);
                messageWindow.controller.menuData.Reverse();
                messageWindow.controller.UpdateElements(evenIfNotCurrent: true);
                messageWindow.controller.UpdateButtonLayout();
                messageWindow.SizeContentToWidth();
            });

            CapabilityManager.SuggestOnscreenKeyboard();

            messageWindow.contextContainer.SetActive(value: false);

            messageWindow.contextFrame.SetActive(true);
            messageWindow.controller.UpdateElements(evenIfNotCurrent: true);
            messageWindow.controller.UpdateButtonLayout();
            messageWindow.bottomContextController?.RefreshButtons();
            messageWindow.Show();
            messageWindow.controller.Reselect(DefaultSelected);
            Action something = delegate () { };
            messageWindow.controller.Update();
            messageWindow.SizeContentToWidth();
            PopupMessage.lastPopupID = POPUP_ID;
        }

        public static async Task<string> WaitNewQommandPalette()
        {
            ControlManager.ResetInput();

            TaskCompletionSource<QudMenuItem> complete = new TaskCompletionSource<QudMenuItem>();
            GameManager.Instance.uiQueue.awaitTask(delegate
            {
                PopupMessage messageWindow = UIManager.getWindow("PopupMessage") as PopupMessage;
                try
                {
                    GameManager.Instance.PushGameView("PopupMessage");
                    string inputDefault = Sidebar.FromCP437("");
                    Action<QudMenuItem> selectedItemCallback = delegate (QudMenuItem i)
                    {
                        complete.SetResult(i);
                    }; Action<QudMenuItem> commandCallback = delegate (QudMenuItem i)
                    {
                        complete.SetResult(i);
                    };
                    Action onHide = delegate
                    {
                        complete.TrySetCanceled();
                        Loading.SetHideLoadStatus(hidden: false);
                    };
                    ShowQommandPalette(messageWindow,
                                                selectedItemCallback,
                                                commandCallback,
                                                onHide);
                }
                catch (Exception ex)
                {
                    MetricsManager.LogError("Error showing popup", ex);
                    complete.TrySetException(ex);
                }
                finally
                {
                    ControlManager.ResetInput();
                }
            });

            complete.Task.Wait();

            GameManager.Instance.PopGameView(bHard: true);
            if (complete.Task.IsCompleted)
            {

                return complete.Task.Result.command;
            }

            if (complete.Task.IsFaulted)
            {
                throw complete.Task.Exception ?? new Exception("Await new popup exception");
            }

            throw new Exception("Popup task was not completed some other way! " + complete?.Task);
        }

    }
}
