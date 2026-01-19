using HarmonyLib;
using System.Collections.Generic;
using System.Reflection.Emit;
using Varocity_QommandPalette.QommandPalette;

[HarmonyPatch(typeof(XRL.Core.XRLCore), "PlayerTurn")]
public class PlayerTurnTranspiler
{
    public static string QOMMAND_ID = "Varocity_QommandPalette";
    public static string CMD_STR_LOC_VAR_INDEX = "11";
    public static string OP_STRING = "ComputeStringHash";
    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        var codes = new List<CodeInstruction>(instructions);
        bool injected = false;

        for (int i = 0; i < codes.Count - 1; i++)
        {
            // Find injection point right before string hashing
            if (codes[i].opcode == OpCodes.Ldloc_S &&
                codes[i].operand.ToString().Contains(CMD_STR_LOC_VAR_INDEX) &&
                i + 1 < codes.Count &&
                codes[i + 1].opcode == OpCodes.Call &&
                codes[i + 1].operand.ToString().Contains(OP_STRING))
            {
                // steal starting labels and slap them on my new case
                var stolenLabels = new List<Label>(codes[i].labels);
                codes[i].labels.Clear();
                Label originalEntryLabel = generator.DefineLabel();
                codes[i].labels.Add(originalEntryLabel); // give the old first case a new label to give back control

                var text2LocalVar = codes[i].operand;
                Label myNewFuncLabel = generator.DefineLabel();

                var newInstructions = new List<CodeInstruction>{
                                // Check if text2 matches your command
                                new CodeInstruction(OpCodes.Ldloc_S, text2LocalVar){ labels = stolenLabels}, // It's not even recognizing my keybind press or qommandID :(
                                new CodeInstruction(OpCodes.Ldstr, QOMMAND_ID),
                                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(string), "op_Equality", new[] { typeof(string), typeof(string) })), // always false atm
                                new CodeInstruction(OpCodes.Brtrue_S, myNewFuncLabel),
                                new CodeInstruction(OpCodes.Br, originalEntryLabel), // Give back control to normal switch
                                
                                // Qommand Pallet Handler
                                new CodeInstruction(OpCodes.Nop) {labels = new List<Label>{myNewFuncLabel } },
                                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(QommandPalette), nameof(QommandPalette.GetQommand))),
                                new CodeInstruction(OpCodes.Stloc_S, text2LocalVar),
                                new CodeInstruction(OpCodes.Br, originalEntryLabel), // Give back control to normal switch
                            };

                codes.InsertRange(i, newInstructions);
                injected = true;

                UnityEngine.Debug.Log("Successfully injected new switch case before switch statement!");
                break;
            }
        }

        if (!injected)
        {
            UnityEngine.Debug.LogWarning("Failed to inject new switch case!");
        }

        return codes;
    }
}