using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace SlimeRancher.EditorTools
{
    // The default font is a dynamic TMP atlas (4096², 85pt SDF). Rendering a glyph it has not seen yet costs
    // ~0.7 s at runtime because the whole atlas texture is re-uploaded, which shows up as a hitch the first
    // time a new item name, description or notice appears. This bakes every character the game's scripts
    // can display into the font asset ahead of time, and re-checks automatically whenever scripts change.
    internal sealed class GameTextGlyphs : AssetPostprocessor
    {
        const string ScriptRoot = "Assets/00.Main/01.Script";
        static bool scheduled;

        [MenuItem("Tools/Fonts/Bake Game Text Glyphs")]
        static void BakeFromMenu() => Bake(rebuild: false, log: true);

        [MenuItem("Tools/Fonts/Rebuild Game Text Atlas (clear and bake)")]
        static void RebuildFromMenu() => Bake(rebuild: true, log: true);

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (scheduled || !imported.Any(path => path.StartsWith(ScriptRoot) && path.EndsWith(".cs"))) return;
            scheduled = true;
            EditorApplication.delayCall += () =>
            {
                scheduled = false;
                if (!EditorApplication.isPlayingOrWillChangePlaymode) Bake(rebuild: false, log: false);
            };
        }

        internal static string GameCharacters()
        {
            var characters = new SortedSet<char>();
            for (char c = ' '; c <= '~'; c++) characters.Add(c);
            characters.Add('…'); // TMP's ellipsis for labels that overflow
            characters.Add(' '); // non-breaking space used by TMP's line breaking
            foreach (var file in Directory.GetFiles(ScriptRoot, "*.cs", SearchOption.AllDirectories))
                foreach (char c in File.ReadAllText(file, Encoding.UTF8))
                    if (c > '~' && !char.IsControl(c) && !char.IsSurrogate(c)) characters.Add(c);
            return new string(characters.ToArray());
        }

        static void Bake(bool rebuild, bool log)
        {
            var font = TMP_Settings.defaultFontAsset;
            if (font == null || font.atlasPopulationMode != AtlasPopulationMode.Dynamic) return;
            string wanted = GameCharacters();
            if (rebuild) font.ClearFontAssetData(setAtlasSizeToZero: false);
            else if (font.HasCharacters(wanted, out List<char> missing))
            {
                if (log) Debug.Log($"[GameTextGlyphs] {font.name} already has all {wanted.Length} game characters.");
                return;
            }
            font.TryAddCharacters(wanted, out string failed);
            EditorUtility.SetDirty(font);
            foreach (var atlas in font.atlasTextures)
                if (atlas != null) EditorUtility.SetDirty(atlas);
            AssetDatabase.SaveAssetIfDirty(font);
            string note = string.IsNullOrEmpty(failed) ? "" : $" Not in the font file: '{failed}'.";
            Debug.Log($"[GameTextGlyphs] Baked {wanted.Length} game characters into {font.name} " +
                      $"({font.characterTable.Count} total).{note}");
        }
    }
}
