using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[InitializeOnLoad]
public static class BringerPhaseTwoAssets
{
    private const string Root = "Assets/Bringer Of Death/Animation/";
    private const string BossController = "Assets/Bosses/BringerOfDeath/BringerOfDeath_Boss.controller";
    private const string SpellController = "Assets/Bosses/BringerOfDeath/BringerSpell.controller";
    private const string SpellPrefab = "Assets/Resources/BringerFallingSpell.prefab";

    static BringerPhaseTwoAssets()
    {
        EditorApplication.delayCall += Setup;
    }

    private static void Setup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BossController);
        var attack = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "Attack.anim");
        var attackPlain = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "Attack-NoEffect.anim");
        var deathPlain = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "Death-NoEffect.anim");
        var death = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "Death.anim");
        var cast = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "Cast.anim");
        var spell = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "Spell.anim");
        if (controller == null || attack == null || death == null || cast == null || spell == null || attackPlain == null || deathPlain == null) return;

        var machine = controller.layers[0].stateMachine;
        bool changed = false;
        foreach (var pair in new[] {
            new System.Collections.Generic.KeyValuePair<string, AnimationClip>("Phase1Attack", attackPlain),
            new System.Collections.Generic.KeyValuePair<string, AnimationClip>("Phase1Death", deathPlain),
            new System.Collections.Generic.KeyValuePair<string, AnimationClip>("Phase2Attack", attack),
            new System.Collections.Generic.KeyValuePair<string, AnimationClip>("Phase2Death", death),
            new System.Collections.Generic.KeyValuePair<string, AnimationClip>("Phase2Cast", cast)
        })
        {
            var state = machine.states.FirstOrDefault(s => s.state.name == pair.Key).state;
            if (state == null) { state = machine.AddState(pair.Key); changed = true; }
            // These states are played explicitly by the AI and must finish once.
            string path = "Assets/Bosses/BringerOfDeath/" + pair.Key + "Once.anim";
            var once = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (once == null)
            {
                once = Object.Instantiate(pair.Value);
                once.name = pair.Key + "Once";
                var settings = AnimationUtility.GetAnimationClipSettings(once);
                settings.loopTime = false;
                AnimationUtility.SetAnimationClipSettings(once, settings);
                AnimationUtility.SetAnimationEvents(once, new AnimationEvent[0]);
                AssetDatabase.CreateAsset(once, path);
                changed = true;
            }
            if (state.motion != once) { state.motion = once; changed = true; }
        }
        if (changed) EditorUtility.SetDirty(controller);

        if (AssetDatabase.LoadAssetAtPath<GameObject>(SpellPrefab) == null)
        {
            var spellController = AssetDatabase.LoadAssetAtPath<AnimatorController>(SpellController);
            if (spellController == null)
                spellController = AnimatorController.CreateAnimatorControllerAtPath(SpellController);
            var spellMachine = spellController.layers[0].stateMachine;
            var state = spellMachine.states.FirstOrDefault(s => s.state.name == "Spell").state;
            if (state == null) state = spellMachine.AddState("Spell");
            state.motion = spell;
            spellMachine.defaultState = state;
            var obj = new GameObject("BringerFallingSpell", typeof(SpriteRenderer), typeof(Animator), typeof(FallingBossSpell));
            obj.GetComponent<SpriteRenderer>().sortingOrder = 15;
            obj.GetComponent<Animator>().runtimeAnimatorController = spellController;
            PrefabUtility.SaveAsPrefabAsset(obj, SpellPrefab);
            Object.DestroyImmediate(obj);
            changed = true;
        }
        if (changed) AssetDatabase.SaveAssets();
    }
}
