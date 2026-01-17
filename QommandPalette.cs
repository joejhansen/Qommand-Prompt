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
using XRL.Messages;
using XRL.UI;

namespace Varocity_QoL.QommandPalette
{
    internal class QommandPalette
    {
        public static char SPACE_1_5 = (char)8194;
        public static char SPACE_2 = (char)8195; // literally what am i doing
        public static string SPACE = $"{SPACE_1_5}{SPACE_2}";
        public static (string, int) GetPrimaryKeybind(GameCommand cmd, char color = 'W')
        {
            string res = "";
            int innerLength = 0;

            if (cmd.keyboardBindings.IsNullOrEmpty()) return (res, innerLength);

            var first = cmd.keyboardBindings.First();
            if (first.Modifier.IsNullOrEmpty()) res = $"[{first.Key}]";
            else res = $"[{first.Modifier}+{first.Key}]";
            innerLength = res.Length;
            res = $"- {{{{{color}|{res}}}}}";
            return (res, innerLength);
        }
        public static string GameCommandToString(GameCommand cmd, char textColor = 'Y', char keybindColor = 'W')
        {


            int maxChars = 60;
            string res = "";
            //string buffer = "";
            if (cmd.DisplayText.IsNullOrEmpty()) return res;
            var (keybindString, keybindLength) = GetPrimaryKeybind(cmd, keybindColor);
            int paddingNeeded = (maxChars - cmd.DisplayText.Length - keybindLength);
            //buffer = buffer.PadRight(paddingNeeded, '-'); // 8194 shows empty but it's longer? 8195 is even longer
            //buffer = buffer.PadRight(paddingNeeded / 2, SPACE_1_5); // 8194 shows empty but it's longer? 8195 is even longer
            res = ($"{{{{{textColor}|{cmd.DisplayText}}}}} {keybindString}");
            return res;
        }
        public static string GetQommand()
        {
            string res = WaitNewQommandPalette().Result;
            return res.IsNullOrEmpty() ? "CmdNone" : res;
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
            return (cmd.ID != "Varocity_QommandPalette") && !(cmd.Category == "Debug" || cmd.Category == "Mouse-specific") && (cmd.Layer == "Adventure" || cmd.Layer == "System" || cmd.Category == "Basic Move / Attack");
        }
        public static List<QudMenuItem> GetAllCommandsToItems()
        {
            //XRL.Messages.MessageQueue.AddPlayerMessage($"'-'");
            //XRL.Messages.MessageQueue.AddPlayerMessage($"'{SPACE_1_5}'");
            //XRL.Messages.MessageQueue.AddPlayerMessage($"'-'");
            //XRL.Messages.MessageQueue.AddPlayerMessage($"'{SPACE_2}'");
            //XRL.Messages.MessageQueue.AddPlayerMessage($"'---'");
            //XRL.Messages.MessageQueue.AddPlayerMessage($"'{SPACE_2}{SPACE_1_5}'");
            //XRL.Messages.MessageQueue.AddPlayerMessage($"'---'");
            //XRL.Messages.MessageQueue.AddPlayerMessage($"'{SPACE_2}{SPACE_2}{SPACE_1_5}'");
            //XRL.Messages.MessageQueue.AddPlayerMessage($"'{SPACE_2}'");
            List<QudMenuItem> res = CommandBindingManager.CommandsByID
            .ToList()
            .Where(item => IncludeCommand(item.Value))
            .Select(item => new QudMenuItem { text = Markup.Transform(GameCommandToString(item.Value)), command = item.Value.ID, hotkey = "" })
            .ToList();
            res.AddRange(AbilityManager.PlayerAbilities
                .Select(item => new QudMenuItem { text = Markup.Transform($"{{{{Y|{item.DisplayName}}}}}"), command = item.Command, hotkey = "" }).ToList());
            //res.AddRange(new List<QudMenuItem> { 
            //new QudMenuItem { text = $"- NO SPACE'-----'", }
            //new QudMenuItem { text = $"- NO SPACE'------'", }
            //,new QudMenuItem {text = $"- SM SPACE'{SPACE_2}{SPACE_2}{SPACE_2}'"}
            //,new QudMenuItem {text = $"- SM SPACE'{SPACE_2}{SPACE_2}{SPACE_2}{SPACE_1_5}'"}
            //,new QudMenuItem {text = $"- SM SPACE'{SPACE_2}{SPACE_2}{SPACE_1_5}{SPACE_1_5}'"}
            //,new QudMenuItem {text = $"- SM SPACE'{SPACE_2}{SPACE_2}{SPACE_1_5}{SPACE_1_5}{SPACE_1_5}'"}
            //,new QudMenuItem {text = $"- SM SPACE'{SPACE_2}{SPACE_2}{SPACE_2}{SPACE_1_5}{SPACE_1_5}'"}

            //});
            return res;
        }
        public static List<QudMenuItem> FuzzySearch(List<QudMenuItem> data, string input, int threshold = 2, int maxResults = 10)
        {
            return data
                .Select(item => new { Item = item, Distance = LevenshteinDistance(item.text.ToLower(), input.ToLower()) })
                .Where(x => x.Distance <= threshold || x.Item.text.ToLower().Contains(input.ToLower()))
                .OrderBy(x => x.Distance)
                .Select(x => x.Item)
                .Take(maxResults)
                .ToList();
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
        public static List<QudMenuItem> Varocity_FilterCommands(List<QudMenuItem> someCommands, string by)
        {
            List<QudMenuItem> res = new();
            if (!by.IsNullOrEmpty())
            {
                res = FuzzySearch(someCommands, by);
            }
            return res;
        }
        public static void ShowQommandPalette(

            PopupMessage messageWindow,
            Action<QudMenuItem> selectedItemCallback = null,
            Action<QudMenuItem> commandCallback = null,
            Action onHide = null)
        {
            var maxWidth = messageWindow.controller.GetComponent<ContentSizeWithMax>().MaximumPreferredSize.x;
            List<QudMenuItem> allPossibleCommands = GetAllCommandsToItems();
            List<QudMenuItem> buttons = PopupMessage.CancelButton;
            CancellationToken cancelToken = default(CancellationToken);
            string PopupID = "CommandPalette";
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
            messageWindow.PopupID = PopupID;
            messageWindow.cancellationToken = cancelToken;
            messageWindow.onHide = onHide;
            messageWindow.canvasGroup.alpha = 0f;
            messageWindow.transform.SetAsLastSibling();
            messageWindow.gameObject.SetActive(value: true);
            messageWindow.Message.SetText("");
            messageWindow.Message.GetComponent<LayoutElement>().minWidth = 0f;
            messageWindow.commandCallback = commandCallback; // TODO: figure out what this is exactly
            messageWindow.selectCallback = selectedItemCallback;
            //messageWindow.selectCallback = delegate (QudMenuItem i) { };
            messageWindow.controller.menuData = new();
            messageWindow.controller.bottomContextOptions = buttons;
            messageWindow.WantsSpecificPrompt = null;

            messageWindow.RestrictChars = RestrictChars;
            messageWindow.inputBox.contentType = TMP_InputField.ContentType.Standard;

            messageWindow.TitleContainer.SetActive(value: true);
            messageWindow.Title.SetText("{{W|Qommand Palette}}");

            messageWindow.inputBox.gameObject.SetActive(value: true);
            if (!messageWindow.controller.inputFields.Contains(messageWindow.inputBox))
            {
                messageWindow.controller.inputFields.Add(messageWindow.inputBox);
            }

            messageWindow.inputBox.text = "";
            messageWindow.inputBox.onValueChanged.RemoveAllListeners();
            messageWindow.inputBox.onValueChanged.AddListener((string s) =>
            {
                messageWindow.controller.menuData = Varocity_FilterCommands(allPossibleCommands, s);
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
            messageWindow.controller.Update();
            messageWindow.SizeContentToWidth();
            PopupMessage.lastPopupID = PopupID;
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
                        //MessageQueue.AddPlayerMessage("MenuData count: " + messageWindow.controller.menuData.Count.ToString() + "\tselectedOption: " + messageWindow.controller.selectedOption);
                        complete.SetResult(i);
                    }; Action<QudMenuItem> commandCallback = delegate (QudMenuItem i)
                    {
                        //MessageQueue.AddPlayerMessage("MenuData count: " + messageWindow.controller.menuData.Count.ToString() + "\tselectedOption: " + messageWindow.controller.selectedOption);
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
