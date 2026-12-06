using Barotrauma;
using Barotrauma.Items.Components;
using Barotrauma.Plugins;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

using System.Runtime.CompilerServices;
[assembly: IgnoresAccessChecksTo("BarotraumaCore")]
[assembly: IgnoresAccessChecksTo("Barotrauma")]
[assembly: IgnoresAccessChecksTo("DedicatedServer")]

namespace ColorfulHealthScanner;

[HarmonyPatch]
public partial class Plugin
{
    public static BooleanSetting? Enabled;

    public partial void InitProjectSpecific()
    {
        Settings.RegisterSetting(new BooleanSetting($"Enabled".ToIdentifier(), true, label: $"Enabled")
        {
            ShowInUI = true,
            ToolTip = "",
            SyncMode = SettingSyncMode.NoSync,
            IsAllowedToSet = (setting, client) => client == null
        });
        Enabled = Settings.RetrieveSetting<BooleanSetting>("Enabled".ToIdentifier());
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Barotrauma.Items.Components.StatusHUD),"DrawCharacterHealthStateInfo")]
    public static bool DrawCharacterHealthStateInfo(StatusHUD __instance, SpriteBatch spriteBatch, Character target, float alpha = 1.0f)
    {
        if (Enabled == null || !Enabled.Value) { return true; }
        Vector2 hudPos = GameMain.GameScreen.Cam.WorldToScreen(target.DrawPosition);
        hudPos += Vector2.UnitX * 50.0f;

        List<LocalizedString> texts = new List<LocalizedString>();
        List<Color> textColors = new List<Color>();
        texts.Add(target.Info == null ? target.DisplayName : target.Info.DisplayName);
        Color nameColor = GUIStyle.TextColorNormal;
        if (Character.Controlled != null && target.TeamID != Character.Controlled.TeamID)
        {
            nameColor = target.TeamID == CharacterTeamType.FriendlyNPC ? Color.SkyBlue : GUIStyle.Red;
        }
        textColors.Add(nameColor);

        if (target.IsDead)
        {
            texts.Add(TextManager.Get("Deceased"));
            textColors.Add(GUIStyle.Red);
            if (target.CauseOfDeath != null)
            {
                texts.Add(
                    target.CauseOfDeath.Affliction?.CauseOfDeathDescription ??
                    TextManager.AddPunctuation(':', TextManager.Get("CauseOfDeath"), TextManager.Get("CauseOfDeath." + target.CauseOfDeath.Type.ToString())));
                textColors.Add(GUIStyle.Red);
            }
        }
        else
        {
            if (target.ShouldShowCustomInteractText)
            {
                texts.Add(target.CustomInteractHUDText);
                textColors.Add(GUIStyle.Green);
            }
            if (__instance.equipper.FocusedCharacter == target)
            {
                if (!target.IsIncapacitated && target.IsPet &&
                    target.AIController is EnemyAIController enemyAI && enemyAI.PetBehavior.CanPlayWith(Character.Controlled))
                {
                    texts.Add(CharacterHUD.GetCachedHudText("PlayHint", InputType.Use));
                    textColors.Add(GUIStyle.Green);
                }
                if (target.CanBeHealedBy(__instance.equipper, checkFriendlyTeam: false))
                {
                    texts.Add(CharacterHUD.GetCachedHudText("HealHint", InputType.Health));
                    textColors.Add(GUIStyle.Green);
                }
                if (target.CanBeDraggedBy(Character.Controlled))
                {
                    texts.Add(CharacterHUD.GetCachedHudText("GrabHint", InputType.Grab));
                    textColors.Add(GUIStyle.Green);
                }
            }

            if (target.IsUnconscious)
            {
                texts.Add(TextManager.Get("Unconscious"));
                textColors.Add(GUIStyle.Orange);
            }
            if (target.Stun > 0.01f)
            {
                texts.Add(TextManager.Get("Stunned"));
                textColors.Add(GUIStyle.Orange);
            }

            if (target.NeedsOxygen)
            {
                int oxygenTextIndex = MathHelper.Clamp((int)Math.Floor((1.0f - (target.Oxygen / 100.0f)) * StatusHUD.OxygenTexts.Length), 0, StatusHUD.OxygenTexts.Length - 1);
                texts.Add(StatusHUD.OxygenTexts[oxygenTextIndex]);
                textColors.Add(Color.Lerp(GUIStyle.Red, GUIStyle.Green, target.Oxygen / 100.0f));
            }

            if (target.Bleeding > 0.0f)
            {
                int bleedingTextIndex = MathHelper.Clamp((int)Math.Floor(target.Bleeding / 100.0f * StatusHUD.BleedingTexts.Length), 0, StatusHUD.BleedingTexts.Length - 1);
                texts.Add(StatusHUD.BleedingTexts[bleedingTextIndex]);
                textColors.Add(Color.Lerp(GUIStyle.Orange, GUIStyle.Red, target.Bleeding / 100.0f));
            }

            var allAfflictions = target.CharacterHealth.GetAllAfflictions();
            Dictionary<AfflictionPrefab, float> combinedAfflictionStrengths = new Dictionary<AfflictionPrefab, float>();
            foreach (Affliction affliction in allAfflictions)
            {
                if (affliction.Strength <= 0f) { continue; }
                if (affliction.Strength < affliction.Prefab.ShowInHealthScannerThreshold)
                {
                    if (target.IsHuman || target.IsOnPlayerTeam || (affliction.Prefab.AfflictionType != AfflictionPrefab.PoisonType && affliction.Prefab.AfflictionType != AfflictionPrefab.ParalysisType))
                    {
                        // Always show the poisons on monsters, because poisoning bigger monsters require multiple doses.
                        // The solution is hacky, but didn't want to introduce an extra property for this.
                        // We also want to have a relatively high thershold for showing the poisons on the scanner on humans, so that it's not instantly clear that a target is poisoned and especially not which poison was used.
                        // Paralysis is treated like a poison but isn't technically a poison, so that we can have multiple afflictions that still are treated the same.
                        continue;
                    }
                }
                if (combinedAfflictionStrengths.ContainsKey(affliction.Prefab))
                {
                    combinedAfflictionStrengths[affliction.Prefab] += affliction.Strength;
                }
                else
                {
                    combinedAfflictionStrengths[affliction.Prefab] = affliction.Strength;
                }
            }

            foreach (AfflictionPrefab affliction in combinedAfflictionStrengths.Keys)
            {
                texts.Add(TextManager.AddPunctuation(':', affliction.Name, Math.Max((int)combinedAfflictionStrengths[affliction], 1).ToString() + " %"));
                //textColors.Add(Color.Lerp(GUIStyle.Orange, GUIStyle.Red, combinedAfflictionStrengths[affliction] / affliction.MaxStrength));
                textColors.Add(CharacterHealth.GetAfflictionIconColor(affliction, combinedAfflictionStrengths[affliction]));
            }
        }

        GUI.DrawString(spriteBatch, hudPos, texts[0].Value, textColors[0] * alpha, Color.Black * 0.7f * alpha, 2, GUIStyle.SubHeadingFont, ForceUpperCase.No);
        hudPos.X += 5.0f * GUI.Scale;
        hudPos.Y += GUIStyle.SubHeadingFont.MeasureString(texts[0].Value).Y;

        hudPos.X = (int)hudPos.X;
        hudPos.Y = (int)hudPos.Y;

        for (int i = 1; i < texts.Count; i++)
        {
            GUI.DrawString(spriteBatch, hudPos, texts[i], textColors[i] * alpha, Color.Black * 0.7f * alpha, 2, GUIStyle.SmallFont);
            hudPos.Y += (int)(GUIStyle.SubHeadingFont.MeasureString(texts[i].Value).Y);
        }
        return false;
    }
}