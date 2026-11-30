using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace AscensionStickers.AscensionStickersCode;

public class AscensionEditions
{
     [HarmonyPatch("UpdateWithRunData")]
     [HarmonyPatch(typeof(ProgressSaveManager))]
     internal class UpdateAscensionEditions
     {
          private static void Postfix(ProgressSaveManager __instance, SerializableRun serializableRun, bool victory)
          {
               bool isSingleplayer = serializableRun.Players.Count == 1;
               bool isDaily = serializableRun.GameMode == GameMode.Daily;
               bool isCustomGame = serializableRun.IsCustomGame;
               bool isDread = serializableRun.GameMode == GameMode.Dread;
               SerializablePlayer? serializablePlayer;
               if (isSingleplayer)
               {
                    serializablePlayer = serializableRun.Players.First<SerializablePlayer>();
               }
               else
               {
                    ulong playerId = PlatformUtil.GetLocalPlayerId(serializableRun.PlatformType);
                    serializablePlayer = serializableRun.Players.FirstOrDefault<SerializablePlayer>((Func<SerializablePlayer, bool>) (p => (long) p.NetId == (long) playerId));
                    if (serializablePlayer == null)
                    {
                         Log.Warn($"Local player with net id {playerId} not found in run! Progress will not be updated");
                         return;
                    }
               }
               
               
               
               
               Dictionary<string,int> cardData = AscensionEditionsFileManager.LoadData();
               if (!isDaily && !isCustomGame)
               {
                    string data = "";
                    foreach (ModelId hash in serializablePlayer.Deck
                                  .Select<SerializableCard, ModelId>((Func<SerializableCard, ModelId>)(c => c.Id))
                                  .ToHashSet<ModelId>())
                    {
                         //CardStats cardStats = __instance.Progress.GetOrCreateCardStats(hash);

                         if (victory)
                         {
                              int ascension = serializableRun.Ascension;
                              if (isDread)
                              {
                                   ascension = 11;
                              }
                              if (cardData.ContainsKey(hash.ToString()))
                              {
                                   data += hash + "," + int.Max(ascension, cardData[hash.ToString()]) + "\n";
                                   cardData.Remove(hash.ToString());
                              }
                              else
                              {
                                   data += hash + "," + ascension + "\n";
                              }
                         }
                    }

                    foreach (string key in cardData.Keys)
                    {
                         data += key + "," + cardData[key] + '\n';
                    }
                    File.WriteAllText("mods\\AscensionEditions\\" + SaveManager.Instance.CurrentProfileId + "\\card.data", data);
                    AscensionEditionsFileManager.LoadData();
               }
          }
     }

     [HarmonyPatch("Reload")]
     [HarmonyPatch(typeof(NCard))]
     internal class ModelAscensionStickers
     {
          private static void Postfix(NCard __instance)
          {
               
               Dictionary<string, int>? cardData = AscensionEditionsFileManager.GetCardData();
               string? cardName = __instance.Model?.ToString().Split(' ')[0];
               if (cardName != null && cardData.ContainsKey(cardName))
               {
                    if (cardData[cardName] == 10)
                    {
                         ApplyShaderAll(__instance, "scenes/balatro_holo.gdshader");
                    }
                    else if (cardData[cardName] == 11)
                    {
                         ApplyShaderAll(__instance, "scenes/balatro_poly.gdshader");
                    }
               }
          }

          private static void ApplyShaderAll(NCard __instance, string shaderPath)
          {
               ApplyShader(__instance, "_portrait",shaderPath);
               ApplyShader(__instance, "_portraitBorder",shaderPath);
               ApplyShader(__instance, "_ancientPortrait",shaderPath);
          }

          private static void ApplyShader(NCard __instance, string fieldName, string shaderPath)
          {
               var textRect = Traverse.Create(__instance).Field(fieldName).GetValue<TextureRect>();
               if (textRect == null)
               {
                    return;
               }
               Shader shaderHolo = GD.Load<Shader>(shaderPath);
               if (__instance.Model.IsUpgraded)
               {
                    shaderHolo = GD.Load<Shader>("scenes/balatro_poly.gdshader");
               }
               ShaderMaterial shaderMaterial = new ShaderMaterial();
               shaderMaterial.Shader = shaderHolo;
               //shaderMaterial.SetShaderParameter();
               ShaderMaterial material = new() { Shader = shaderHolo };
               textRect.Material = material;

          }
     }
}