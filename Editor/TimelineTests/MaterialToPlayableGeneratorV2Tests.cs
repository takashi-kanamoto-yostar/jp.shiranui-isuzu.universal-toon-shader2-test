using System.Collections.Generic;

using NUnit.Framework;

using IsuzuToonShader2.Editor.Automation.MaterialTimelineGenerator;
using IsuzuToonShader2.Editor.Automation.ShaderCodeGenerator;
using IsuzuToonShader2.Editor.Tests.TestUtilities;

namespace IsuzuToonShader2.Editor.Tests.TimelineTests
{
    [TestFixture]
    public class MaterialToPlayableGeneratorV2Tests
    {
        // ===== Helper =====

        private static TrackDefinition SimpleTrack(params ShaderProperty[] properties)
        {
            return new TrackDefinition("TestGroup", TrackVisibility.Public, new List<ShaderProperty>(properties));
        }

        private static TrackDefinition TrackWithEnum(ShaderProperty[] properties = null)
        {
            var enumDef = new EnumDefinition(
                "ShadowControlType", "shadowControlType", "_ShadowControlType", TrackVisibility.Internal,
                new[]
                {
                    new EnumValue("DualStep", "_SHADOWCONTROLTYPE_DUALSTEP"),
                    new EnumValue("Ramp", "_SHADOWCONTROLTYPE_RAMP"),
                    new EnumValue("SDF", "_SHADOWCONTROLTYPE_SDF"),
                });

            return new TrackDefinition("ShadowControl", TrackVisibility.Internal,
                properties != null ? new List<ShaderProperty>(properties) : new List<ShaderProperty>(),
                enumDefinitions: new[] { enumDef });
        }

        private static TrackDefinition TrackWithTransform()
        {
            var transformDef = new TransformDefinition(
                "shadowLightDirection", "_ShadowDirectionOverride", "_UseShadowDirectionOverride",
                new[] { new TransformExtraKeyword("_OVERRIDE_SHADOW_DIRECTION", false) });

            return new TrackDefinition("ShadowControl", TrackVisibility.Internal,
                new List<ShaderProperty> { ShaderPropertyBuilder.Float("_SelfShadowStrength", "Shadow Control") },
                transformDefinitions: new[] { transformDef });
        }

        private static TrackDefinition TrackWithVector2()
        {
            return new TrackDefinition("Rim", TrackVisibility.Internal,
                new List<ShaderProperty> { ShaderPropertyBuilder.Vector("_RimOffset", "Rim") },
                vector2Overrides: new[] { "_RimOffset" });
        }

        private static TrackDefinition TrackWithCustomProperty()
        {
            return new TrackDefinition("ContactShadow", TrackVisibility.Public,
                new List<ShaderProperty>(),
                customProperties: new[]
                {
                    new CustomProperty("float", "useContactShadow", "_UseContactShadow", "0f", BlendMode.Lerp),
                    new CustomProperty("Color", "shadowColor", "_ShadowColor", "Color.black", BlendMode.ColorLerp),
                });
        }

        // ===== Phase 3: Behaviour =====

        [Test]
        public void GenerateBehaviour_BasicTypes_ProducesCorrectFields()
        {
            var track = SimpleTrack(
                ShaderPropertyBuilder.Float("_Alpha", "TestGroup"),
                ShaderPropertyBuilder.Color("_BaseColor", "TestGroup"),
                ShaderPropertyBuilder.Texture("_MainTex", "TestGroup"),
                ShaderPropertyBuilder.Int("_IntProp", "TestGroup"));

            var content = MaterialToPlayableGeneratorV2.GenerateBehaviourContent(track);

            Assert.That(content, Does.Contain("public float alpha;"));
            Assert.That(content, Does.Contain("[ColorUsage(false, true)] public Color baseColor = Color.black;"));
            Assert.That(content, Does.Contain("public Texture mainTex;"));
            Assert.That(content, Does.Contain("public int intProp;"));
        }

        [Test]
        public void GenerateBehaviour_WithEnum_ProducesEnumField()
        {
            var track = TrackWithEnum();
            var content = MaterialToPlayableGeneratorV2.GenerateBehaviourContent(track);

            Assert.That(content, Does.Contain("public ShadowControlType shadowControlType = ShadowControlType.DualStep;"));
            Assert.That(content, Does.Contain("[NotKeyable] public bool overridableShadowControlType = false;"));
        }

        [Test]
        public void GenerateBehaviour_WithVector2_ProducesVector2Field()
        {
            var track = TrackWithVector2();
            var content = MaterialToPlayableGeneratorV2.GenerateBehaviourContent(track);

            Assert.That(content, Does.Contain("public Vector2 rimOffset;"));
        }

        [Test]
        public void GenerateBehaviour_WithCustomProperty_ProducesCustomField()
        {
            var track = TrackWithCustomProperty();
            var content = MaterialToPlayableGeneratorV2.GenerateBehaviourContent(track);

            Assert.That(content, Does.Contain("public float useContactShadow = 0f;"));
            Assert.That(content, Does.Contain("public Color shadowColor = Color.black;"));
            Assert.That(content, Does.Contain("[NotKeyable] public bool overridableUseContactShadow = false;"));
            Assert.That(content, Does.Contain("[NotKeyable] public bool overridableShadowColor = false;"));
        }

        [Test]
        public void GenerateBehaviour_WithTransform_ProducesTransformField()
        {
            var track = TrackWithTransform();
            var content = MaterialToPlayableGeneratorV2.GenerateBehaviourContent(track);

            Assert.That(content, Does.Contain("public Transform shadowLightDirection;"));
            // Transforms do NOT have override flags
            Assert.That(content, Does.Not.Contain("overridableShadowLightDirection"));
        }

        [Test]
        public void GenerateBehaviour_InternalVisibility()
        {
            var track = new TrackDefinition("Test", TrackVisibility.Internal,
                new List<ShaderProperty> { ShaderPropertyBuilder.Float("_Prop", "Test") });
            var content = MaterialToPlayableGeneratorV2.GenerateBehaviourContent(track);

            Assert.That(content, Does.Contain("internal sealed class TestBehaviour"));
        }

        // ===== Phase 4: Clip =====

        [Test]
        public void GenerateClip_Basic_ProducesOneLiner()
        {
            var track = SimpleTrack(ShaderPropertyBuilder.Float("_Alpha", "TestGroup"));
            var content = MaterialToPlayableGeneratorV2.GenerateClipContent(track);

            Assert.That(content, Does.Contain("ClipCaps clipCaps => ClipCaps.Blending;"));
            Assert.That(content, Does.Contain("ScriptPlayable<TestGroupBehaviour>.Create(graph, this.template);"));
            Assert.That(content, Does.Not.Contain("ExposedReference"));
        }

        [Test]
        public void GenerateClip_WithTransform_ProducesExposedReference()
        {
            var track = TrackWithTransform();
            var content = MaterialToPlayableGeneratorV2.GenerateClipContent(track);

            Assert.That(content, Does.Contain("public ExposedReference<Transform> shadowLightDirection"));
            Assert.That(content, Does.Contain("behaviour.shadowLightDirection = this.shadowLightDirection.Resolve(graph.GetResolver());"));
        }

        // ===== Phase 5: Mixer =====

        [Test]
        public void GenerateMixer_BasicFloat_ProducesLerpBlending()
        {
            var track = SimpleTrack(ShaderPropertyBuilder.Float("_Alpha", "TestGroup"));
            var content = MaterialToPlayableGeneratorV2.GenerateMixerBehaviourContent(track);

            Assert.That(content, Does.Contain("Mathf.Lerp(this.defaultAlpha, blendedAlpha, totalWeight)"));
            Assert.That(content, Does.Contain("propertyBlock.SetFloat(Alpha,"));
        }

        [Test]
        public void GenerateMixer_Color_ProducesColorLerp()
        {
            var track = SimpleTrack(ShaderPropertyBuilder.Color("_BaseColor", "TestGroup"));
            var content = MaterialToPlayableGeneratorV2.GenerateMixerBehaviourContent(track);

            Assert.That(content, Does.Contain("Color.Lerp(this.defaultBaseColor, blendedBaseColor, totalWeight)"));
        }

        [Test]
        public void GenerateMixer_WithEnum_ProducesKeywordSwitching()
        {
            var track = TrackWithEnum();
            var content = MaterialToPlayableGeneratorV2.GenerateMixerBehaviourContent(track);

            // First frame: read enum as float cast
            Assert.That(content, Does.Contain("(ShadowControlType)this.propertyBlock.GetFloat(ShadowControlType)"));
            // Greatest weight: set enum + keywords
            Assert.That(content, Does.Contain("CoreUtils.SetKeyword(data.Material, \"_SHADOWCONTROLTYPE_DUALSTEP\""));
            Assert.That(content, Does.Contain("CoreUtils.SetKeyword(data.Material, \"_SHADOWCONTROLTYPE_RAMP\""));
            // OnPlayableDestroy: revert keywords
            Assert.That(content, Does.Contain("OnPlayableDestroy"));
        }

        [Test]
        public void GenerateMixer_WithTransform_ProducesDirectionOverride()
        {
            var track = TrackWithTransform();
            var content = MaterialToPlayableGeneratorV2.GenerateMixerBehaviourContent(track);

            Assert.That(content, Does.Contain("-input.shadowLightDirection.forward"));
            Assert.That(content, Does.Contain("SetFloat(UseShadowDirectionOverride,"));
            Assert.That(content, Does.Contain("SetVector(ShadowDirectionOverride,"));
            // Extra keyword restore in revert
            Assert.That(content, Does.Contain("\"_OVERRIDE_SHADOW_DIRECTION\""));
        }

        [Test]
        public void GenerateMixer_WithVector2_ProducesVector2Lerp()
        {
            var track = TrackWithVector2();
            var content = MaterialToPlayableGeneratorV2.GenerateMixerBehaviourContent(track);

            Assert.That(content, Does.Contain("var blendedRimOffset = Vector2.zero;"));
            Assert.That(content, Does.Contain("Vector2.Lerp(this.defaultRimOffset, blendedRimOffset, totalWeight)"));
        }

        [Test]
        public void GenerateMixer_WithCustomProperty_ProducesBlending()
        {
            var track = TrackWithCustomProperty();
            var content = MaterialToPlayableGeneratorV2.GenerateMixerBehaviourContent(track);

            Assert.That(content, Does.Contain("var blendedUseContactShadow = 0f;"));
            Assert.That(content, Does.Contain("var blendedShadowColor = Color.black;"));
            Assert.That(content, Does.Contain("Mathf.Lerp(this.defaultUseContactShadow, blendedUseContactShadow, totalWeight)"));
            Assert.That(content, Does.Contain("Color.Lerp(this.defaultShadowColor, blendedShadowColor, totalWeight)"));
        }

        [Test]
        public void GenerateMixer_ProducesOnPlayableDestroy()
        {
            var track = SimpleTrack(ShaderPropertyBuilder.Float("_Alpha", "TestGroup"));
            var content = MaterialToPlayableGeneratorV2.GenerateMixerBehaviourContent(track);

            Assert.That(content, Does.Contain("public override void OnPlayableDestroy(Playable playable)"));
            Assert.That(content, Does.Contain("this.firstFrameHappened = false;"));
        }

        // ===== Phase 6: Track =====

        [Test]
        public void GenerateTrack_ProducesTrackBindingType()
        {
            var track = SimpleTrack(ShaderPropertyBuilder.Float("_Alpha", "TestGroup"));
            var content = MaterialToPlayableGeneratorV2.GenerateTrackContent(track);

            Assert.That(content, Does.Contain("[TrackBindingType(typeof(TimelineMaterialGroup))]"));
            Assert.That(content, Does.Contain("[TrackClipType(typeof(TestGroupClip))]"));
            Assert.That(content, Does.Contain("public sealed class TestGroupTrack : TrackAsset"));
        }

        [Test]
        public void GenerateTrack_WithInternalVisibility()
        {
            var track = new TrackDefinition("Test", TrackVisibility.Internal,
                new List<ShaderProperty> { ShaderPropertyBuilder.Float("_Prop", "Test") });
            var content = MaterialToPlayableGeneratorV2.GenerateTrackContent(track);

            Assert.That(content, Does.Contain("internal sealed class TestTrack : TrackAsset"));
        }

        // ===== Phase 6: Drawer =====

        [Test]
        public void GenerateDrawer_WithAllTypes_RegistersAllProperties()
        {
            var enumDef = new EnumDefinition("TestEnum", "testEnum", "_TestEnum", TrackVisibility.Internal,
                new[] { new EnumValue("A", "_A") });
            var transformDef = new TransformDefinition("lightDir", "_LightDir", "_UseLightDir");
            var customProp = new CustomProperty("float", "customFloat", "_Custom", "0f", BlendMode.Lerp);

            var track = new TrackDefinition("Test", TrackVisibility.Public,
                new List<ShaderProperty> { ShaderPropertyBuilder.Float("_Alpha", "Test") },
                enumDefinitions: new[] { enumDef },
                transformDefinitions: new[] { transformDef },
                customProperties: new[] { customProp });

            var content = MaterialToPlayableGeneratorV2.GenerateDrawerContent(track);

            Assert.That(content, Does.Contain("private OverridableSerializedProperty alphaProp;"));
            Assert.That(content, Does.Contain("private OverridableSerializedProperty testEnumProp;"));
            Assert.That(content, Does.Contain("private OverridableSerializedProperty customFloatProp;"));
            Assert.That(content, Does.Contain("private OverridableSerializedProperty lightDirProp;"));
            Assert.That(content, Does.Contain("this.Properties = new OverridableSerializedProperty[]"));
        }

        // ===== Phase 6: ClipEditor =====

        [Test]
        public void GenerateClipEditor_ProducesEmptyEditor()
        {
            var track = SimpleTrack(ShaderPropertyBuilder.Float("_Alpha", "TestGroup"));
            var content = MaterialToPlayableGeneratorV2.GenerateClipEditorContent(track);

            Assert.That(content, Does.Contain("[CustomEditor(typeof(TestGroupClip))]"));
            Assert.That(content, Does.Contain("internal sealed class TestGroupClipEditor : UnityEditor.Editor { }"));
        }

        // ===== Phase 7: Enum =====

        [Test]
        public void GenerateEnum_ProducesCorrectValues()
        {
            var enumDef = new EnumDefinition(
                "ShadowControlType", "shadowControlType", "_ShadowControlType", TrackVisibility.Internal,
                new[]
                {
                    new EnumValue("DualStep", "_SHADOWCONTROLTYPE_DUALSTEP"),
                    new EnumValue("Ramp", "_SHADOWCONTROLTYPE_RAMP"),
                    new EnumValue("SDF", "_SHADOWCONTROLTYPE_SDF"),
                });

            var content = MaterialToPlayableGeneratorV2.GenerateEnumContent(enumDef, "ShadowControl");

            Assert.That(content, Does.Contain("namespace IsuzuToonShader2.Timeline.Material.ShadowControlTrack"));
            Assert.That(content, Does.Contain("internal enum ShadowControlType"));
            Assert.That(content, Does.Contain("DualStep,"));
            Assert.That(content, Does.Contain("Ramp,"));
            Assert.That(content, Does.Contain("SDF,"));
        }
    }
}
