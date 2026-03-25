using System.Collections.Generic;
using System.Linq;

using NUnit.Framework;

using IsuzuToonShader2.Editor.Automation.MaterialTimelineGenerator;
using IsuzuToonShader2.Editor.Automation.ShaderCodeGenerator;
using IsuzuToonShader2.Editor.Tests.TestUtilities;

namespace IsuzuToonShader2.Editor.Tests.TimelineTests
{
    [TestFixture]
    public class TrackDefinitionBuilderTests
    {
        // ===== TrackDefinition 基本テスト =====

        [Test]
        public void TrackDefinition_CanBeConstructed()
        {
            var props = new List<ShaderProperty>
            {
                ShaderPropertyBuilder.Float("_TestFloat", "TestGroup"),
            };

            var def = new TrackDefinition("TestGroup", TrackVisibility.Public, props);

            Assert.That(def.TrackName, Is.EqualTo("TestGroup"));
            Assert.That(def.Visibility, Is.EqualTo(TrackVisibility.Public));
            Assert.That(def.ShaderProperties.Count, Is.EqualTo(1));
            Assert.That(def.HasEnums, Is.False);
            Assert.That(def.HasTransforms, Is.False);
            Assert.That(def.HasCustomProperties, Is.False);
            Assert.That(def.VisibilityKeyword, Is.EqualTo("public"));
        }

        [Test]
        public void TrackDefinition_Internal_HasCorrectKeyword()
        {
            var def = new TrackDefinition("Test", TrackVisibility.Internal, new List<ShaderProperty>());
            Assert.That(def.VisibilityKeyword, Is.EqualTo("internal"));
        }

        [Test]
        public void TrackDefinition_WithEnums_HasEnumsIsTrue()
        {
            var enumDef = new EnumDefinition(
                "TestEnum", "testEnum", "_TestEnum", TrackVisibility.Internal,
                new[] { new EnumValue("ValueA", "_TESTENUM_VALUEA") });

            var def = new TrackDefinition("Test", TrackVisibility.Public, new List<ShaderProperty>(),
                enumDefinitions: new[] { enumDef });

            Assert.That(def.HasEnums, Is.True);
        }

        [Test]
        public void TrackDefinition_IsVector2_DetectsOverrides()
        {
            var def = new TrackDefinition("Test", TrackVisibility.Public, new List<ShaderProperty>(),
                vector2Overrides: new[] { "_RimOffset", "_RimMoveMultiplier" });

            Assert.That(def.IsVector2("_RimOffset"), Is.True);
            Assert.That(def.IsVector2("_RimMoveMultiplier"), Is.True);
            Assert.That(def.IsVector2("_OtherVector"), Is.False);
        }

        [Test]
        public void EnumDefinition_DefaultValue_ReturnsFirstValueName()
        {
            var enumDef = new EnumDefinition(
                "ShadowControlType", "shadowControlType", "_ShadowControlType", TrackVisibility.Internal,
                new[]
                {
                    new EnumValue("DualStep", "_SHADOWCONTROLTYPE_DUALSTEP"),
                    new EnumValue("Ramp", "_SHADOWCONTROLTYPE_RAMP"),
                });

            Assert.That(enumDef.DefaultValue, Is.EqualTo("ShadowControlType.DualStep"));
        }

        // ===== TrackDefinitionBuilder テスト =====

        private IGrouping<string, ShaderProperty>[] CreateGroupedProperties(params ShaderProperty[] properties)
        {
            return properties.GroupBy(p => p.GroupName).ToArray();
        }

        [Test]
        public void Build_SingleGroup_CreatesTrack()
        {
            var groups = this.CreateGroupedProperties(
                ShaderPropertyBuilder.Float("_UseEmission", "Emission"),
                ShaderPropertyBuilder.Color("_EmissionColor", "Emission"));

            var manifest = new[]
            {
                new TrackManifestEntry("Emission", sourceGroups: new[] { "Emission" }),
            };

            var result = TrackDefinitionBuilder.Build(groups, manifest);

            Assert.That(result.Length, Is.EqualTo(1));
            Assert.That(result[0].TrackName, Is.EqualTo("Emission"));
            Assert.That(result[0].ShaderProperties.Count, Is.EqualTo(2));
        }

        [Test]
        public void Build_WithMergedGroups_CombinesProperties()
        {
            var groups = this.CreateGroupedProperties(
                ShaderPropertyBuilder.Float("_ShadeRampMap", "Shadow Control Ramp"),
                ShaderPropertyBuilder.Float("_SelfShadowStrength", "Shadow Control Common"),
                ShaderPropertyBuilder.Float("_CastShadowStrength", "Shadow Control Common"));

            var manifest = new[]
            {
                new TrackManifestEntry("ShadowControl",
                    sourceGroups: new[] { "Shadow Control Ramp", "Shadow Control Common" }),
            };

            var result = TrackDefinitionBuilder.Build(groups, manifest);

            Assert.That(result.Length, Is.EqualTo(1));
            Assert.That(result[0].TrackName, Is.EqualTo("ShadowControl"));
            Assert.That(result[0].ShaderProperties.Count, Is.EqualTo(3));
        }

        [Test]
        public void Build_SkipsEntryWithNoMatchingGroups()
        {
            var groups = this.CreateGroupedProperties(
                ShaderPropertyBuilder.Float("_Prop", "SomeGroup"));

            var manifest = new[]
            {
                new TrackManifestEntry("Missing", sourceGroups: new[] { "NonExistentGroup" }),
            };

            var result = TrackDefinitionBuilder.Build(groups, manifest);

            Assert.That(result.Length, Is.EqualTo(0));
        }

        [Test]
        public void Build_CustomPropertyOnly_CreatesTrack()
        {
            var groups = this.CreateGroupedProperties(); // no shader properties

            var manifest = new[]
            {
                new TrackManifestEntry("ContactShadow",
                    customProperties: new[]
                    {
                        new CustomProperty("float", "useContactShadow", "_UseContactShadow", "0f", BlendMode.Lerp),
                    }),
            };

            var result = TrackDefinitionBuilder.Build(groups, manifest);

            Assert.That(result.Length, Is.EqualTo(1));
            Assert.That(result[0].TrackName, Is.EqualTo("ContactShadow"));
            Assert.That(result[0].HasCustomProperties, Is.True);
        }

        [Test]
        public void Build_WithExcludeProperties_FiltersOut()
        {
            var groups = this.CreateGroupedProperties(
                ShaderPropertyBuilder.Float("_Keep", "TestGroup"),
                ShaderPropertyBuilder.Float("_Remove", "TestGroup"));

            var manifest = new[]
            {
                new TrackManifestEntry("Test",
                    sourceGroups: new[] { "TestGroup" },
                    excludeProperties: new[] { "_Remove" }),
            };

            var result = TrackDefinitionBuilder.Build(groups, manifest);

            Assert.That(result[0].ShaderProperties.Count, Is.EqualTo(1));
            Assert.That(result[0].ShaderProperties[0].Name, Is.EqualTo("_Keep"));
        }

        [Test]
        public void Build_PropagatesVisibilityAndEnums()
        {
            var groups = this.CreateGroupedProperties(
                ShaderPropertyBuilder.Float("_Prop", "Rim"));

            var enumDef = new EnumDefinition(
                "RimType", "rimType", "_RimType", TrackVisibility.Internal,
                new[] { new EnumValue("Fresnel", "_RIMTYPE_FRESNEL") });

            var manifest = new[]
            {
                new TrackManifestEntry("Rim",
                    visibility: TrackVisibility.Internal,
                    sourceGroups: new[] { "Rim" },
                    enumDefinitions: new[] { enumDef }),
            };

            var result = TrackDefinitionBuilder.Build(groups, manifest);

            Assert.That(result[0].Visibility, Is.EqualTo(TrackVisibility.Internal));
            Assert.That(result[0].HasEnums, Is.True);
            Assert.That(result[0].EnumDefinitions[0].EnumName, Is.EqualTo("RimType"));
        }

        [Test]
        public void Build_PropagatesVector2Overrides()
        {
            var groups = this.CreateGroupedProperties(
                ShaderPropertyBuilder.Vector("_RimOffset", "Rim"));

            var manifest = new[]
            {
                new TrackManifestEntry("Rim",
                    sourceGroups: new[] { "Rim" },
                    vector2Overrides: new[] { "_RimOffset" }),
            };

            var result = TrackDefinitionBuilder.Build(groups, manifest);

            Assert.That(result[0].IsVector2("_RimOffset"), Is.True);
        }
    }
}
