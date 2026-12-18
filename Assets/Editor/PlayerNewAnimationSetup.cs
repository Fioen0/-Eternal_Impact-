using System.Linq;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class PlayerNewAnimationSetup
{
    private const string Folder = "Assets/PlayerNew/";
    static PlayerNewAnimationSetup() { EditorApplication.delayCall += Setup; }

    private static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Sprite[] actions = Import(Folder + "PlayerActions.png", 4, 3);
        Sprite[] walk = Import(Folder + "PlayerWalk.png", 4, 1);
        if (actions.Length < 8 || walk.Length < 4) return;
        SetClip("Assets/Player_Idle.anim", new[] { actions[0] }, 0.1f, true, false);
        SetClip("Assets/Player_Run.anim", walk, 0.12f, true, false);
        SetClip("Assets/PlayerNew/Player_Fall.anim", new[] { walk[0] }, 0.1f, true, false);
        SetClip("Assets/Player_Attack.anim", new[] { actions[4], actions[6], actions[7] }, 0.14f, false, true);
        SetClip("Assets/PlayerNew/Player_Jump.anim", new[] { actions[4] }, 0.1f, true, false);
        SetClip("Assets/PlayerNew/Player_Parry.anim", new[] { actions[9], actions[10] }, 0.15f, false, false);
        var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>("Assets/Player_Animator.controller");
        if (controller != null)
        {
            var machine = controller.layers[0].stateMachine;
            foreach (string name in new[] { "Player_Jump", "Player_Parry", "Player_Fall" })
            {
                var state = machine.states.FirstOrDefault(x => x.state.name == name).state;
                if (state == null) state = machine.AddState(name);
                state.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + name + ".anim");
            }
            EditorUtility.SetDirty(controller);
        }
        AssetDatabase.SaveAssets();
    }

    private static Sprite[] Import(string path, int columns, int rows)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return new Sprite[0];
        if (importer.userData != "PlayerNew64")
        {
            var cells = new SpriteMetaData[columns * rows];
            for (int i = 0; i < cells.Length; i++)
                cells[i] = new SpriteMetaData {
                    name = "Frame_" + i.ToString("D2"),
                    rect = new Rect(i % columns * 64, (rows - 1 - i / columns) * 64, 64, 64),
                    alignment = (int)SpriteAlignment.Center
                };
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 64;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
#pragma warning disable 618
            importer.spritesheet = cells;
#pragma warning restore 618
            importer.userData = "PlayerNew64";
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).ToArray();
    }

    private static void SetClip(string path, Sprite[] sprites, float step, bool loop, bool attack)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            if (!path.StartsWith(Folder)) return;
            clip = new AnimationClip { name = System.IO.Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(clip, path);
        }
        string marker = "PlayerNew64_" + path;
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = sprites.Select((sprite, i) => new ObjectReferenceKeyframe { time = i * step, value = sprite }).ToList();
        keys.Add(new ObjectReferenceKeyframe { time = sprites.Length * step - 0.001f, value = sprites[sprites.Length - 1] });
        var previous = AnimationUtility.GetObjectReferenceCurve(clip, binding);
        if (previous != null && previous.Length == keys.Count && previous[0].value == sprites[0]) return;
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AnimationUtility.SetAnimationEvents(clip, attack ? new[] {
            new AnimationEvent { time = step * 1.5f, functionName = "HitCheck" },
            new AnimationEvent { time = step * 3f, functionName = "AttackFinished" }
        } : new AnimationEvent[0]);
        EditorUtility.SetDirty(clip);
    }
}
