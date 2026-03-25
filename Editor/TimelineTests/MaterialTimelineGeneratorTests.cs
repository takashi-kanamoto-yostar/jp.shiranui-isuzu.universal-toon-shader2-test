using System.Collections.Generic;
using System.Linq;

using NUnit.Framework;

using IsuzuToonShader2.Editor.Automation.MaterialTimelineGenerator;
using IsuzuToonShader2.Editor.Automation.ShaderCodeGenerator;
using IsuzuToonShader2.Editor.Tests.TestUtilities;

namespace IsuzuToonShader2.Editor.Tests.TimelineTests
{
    [TestFixture]
    public class MaterialTimelineGeneratorTests
    {
        private IGrouping<string, ShaderProperty> CreateGroup(string groupName, params ShaderProperty[] properties)
        {
            return properties.ToList().GroupBy(p => p.GroupName).First();
        }

        // ===== GeneratePlayableBehaviourContent =====

        [Test]
        public void GenerateBehaviourContent_FloatProperty_ProducesFloatField()
        {
            // Arrange
            var group = this.CreateGroup("TestGroup", ShaderPropertyBuilder.Float("_TestFloat", "TestGroup"));

            // Act
            var content = MaterialToPlayableGenerator.GeneratePlayableBehaviourContent(group);

            // Assert
            Assert.That(content, Does.Contain("public float testFloat;"));
        }

        [Test]
        public void GenerateBehaviourContent_ColorProperty_ProducesColorFieldWithUsage()
        {
            // Arrange
            var group = this.CreateGroup("TestGroup", ShaderPropertyBuilder.Color("_TestColor", "TestGroup"));

            // Act
            var content = MaterialToPlayableGenerator.GeneratePlayableBehaviourContent(group);

            // Assert
            Assert.That(content, Does.Contain("[ColorUsage(false, true)] public Color testColor = Color.black;"));
        }

        [Test]
        public void GenerateBehaviourContent_TextureProperty_ProducesTextureField()
        {
            // Arrange
            var group = this.CreateGroup("TestGroup", ShaderPropertyBuilder.Texture("_TestTex", "TestGroup"));

            // Act
            var content = MaterialToPlayableGenerator.GeneratePlayableBehaviourContent(group);

            // Assert
            Assert.That(content, Does.Contain("public Texture testTex;"));
        }

        [Test]
        public void GenerateBehaviourContent_IntProperty_ProducesIntField()
        {
            // Arrange
            var group = this.CreateGroup("TestGroup", ShaderPropertyBuilder.Int("_TestInt", "TestGroup"));

            // Act
            var content = MaterialToPlayableGenerator.GeneratePlayableBehaviourContent(group);

            // Assert
            Assert.That(content, Does.Contain("public int testInt;"));
        }

        [Test]
        public void GenerateBehaviourContent_AllProperties_HaveOverrideFlags()
        {
            // Arrange
            var group = this.CreateGroup("TestGroup",
                ShaderPropertyBuilder.Float("_Alpha", "TestGroup"),
                ShaderPropertyBuilder.Color("_BaseColor", "TestGroup"),
                ShaderPropertyBuilder.Texture("_MainTex", "TestGroup"));

            // Act
            var content = MaterialToPlayableGenerator.GeneratePlayableBehaviourContent(group);

            // Assert
            Assert.That(content, Does.Contain("[NotKeyable] public bool overridableAlpha = false;"));
            Assert.That(content, Does.Contain("[NotKeyable] public bool overridableBaseColor = false;"));
            Assert.That(content, Does.Contain("[NotKeyable] public bool overridableMainTex = false;"));
        }

        // ===== GenerateClipContent =====

        [Test]
        public void GenerateClipContent_ProducesClipCapsBlending()
        {
            // Arrange
            var group = this.CreateGroup("TestGroup", ShaderPropertyBuilder.Float("_TestFloat", "TestGroup"));

            // Act
            var content = MaterialToPlayableGenerator.GenerateClipContent(group);

            // Assert
            Assert.That(content, Does.Contain("ClipCaps clipCaps => ClipCaps.Blending;"));
            Assert.That(content, Does.Contain("ScriptPlayable<TestGroupBehaviour>.Create"));
        }

        // ===== GenerateMixerBehaviourContent =====

        [Test]
        public void GenerateMixerContent_FloatProperty_ProducesLerpBlending()
        {
            // Arrange
            var group = this.CreateGroup("TestGroup", ShaderPropertyBuilder.Float("_TestFloat", "TestGroup"));

            // Act
            var content = MaterialToPlayableGenerator.GenerateMixerBehaviourContent(group);

            // Assert
            Assert.That(content, Does.Contain("Mathf.Lerp(this.defaultTestFloat, blendedTestFloat, totalWeight)"));
            Assert.That(content, Does.Contain("propertyBlock.SetFloat("));
        }

        [Test]
        public void GenerateMixerContent_ColorProperty_ProducesColorLerp()
        {
            // Arrange
            var group = this.CreateGroup("TestGroup", ShaderPropertyBuilder.Color("_TestColor", "TestGroup"));

            // Act
            var content = MaterialToPlayableGenerator.GenerateMixerBehaviourContent(group);

            // Assert
            Assert.That(content, Does.Contain("Color.Lerp(this.defaultTestColor, blendedTestColor, totalWeight)"));
            Assert.That(content, Does.Contain("propertyBlock.SetColor("));
        }

        [Test]
        public void GenerateMixerContent_TextureProperty_ProducesDiscreteBlending()
        {
            // Arrange
            var group = this.CreateGroup("TestGroup", ShaderPropertyBuilder.Texture("_TestTex", "TestGroup"));

            // Act
            var content = MaterialToPlayableGenerator.GenerateMixerBehaviourContent(group);

            // Assert
            Assert.That(content, Does.Contain("propertyBlock.SetTexture("));
            Assert.That(content, Does.Contain("inputWeight > greatestWeight"));
        }

        [Test]
        public void GenerateMixerContent_ProducesOnPlayableDestroy()
        {
            // Arrange
            var group = this.CreateGroup("TestGroup",
                ShaderPropertyBuilder.Float("_TestFloat", "TestGroup"));

            // Act
            var content = MaterialToPlayableGenerator.GenerateMixerBehaviourContent(group);

            // Assert
            Assert.That(content, Does.Contain("public override void OnPlayableDestroy(Playable playable)"));
            Assert.That(content, Does.Contain("this.firstFrameHappened = false;"));
            Assert.That(content, Does.Contain("if (this.materialGroup == null) return;"));
        }

        // ===== GenerateTrackContent =====

        [Test]
        public void GenerateTrackContent_ProducesTrackBindingType()
        {
            // Arrange
            var group = this.CreateGroup("TestGroup", ShaderPropertyBuilder.Float("_TestFloat", "TestGroup"));

            // Act
            var content = MaterialToPlayableGenerator.GenerateTrackContent(group);

            // Assert
            Assert.That(content, Does.Contain("[TrackBindingType(typeof(TimelineMaterialGroup))]"));
            Assert.That(content, Does.Contain("[TrackClipType(typeof(TestGroupClip))]"));
        }

        // ===== GenerateDrawerContent =====

        [Test]
        public void GenerateDrawerContent_RegistersAllProperties()
        {
            // Arrange
            var group = this.CreateGroup("TestGroup",
                ShaderPropertyBuilder.Float("_Alpha", "TestGroup"),
                ShaderPropertyBuilder.Color("_BaseColor", "TestGroup"));

            // Act
            var content = MaterialToPlayableGenerator.GenerateDrawerContent(group);

            // Assert
            Assert.That(content, Does.Contain("private OverridableSerializedProperty alphaProp;"));
            Assert.That(content, Does.Contain("private OverridableSerializedProperty baseColorProp;"));
            Assert.That(content, Does.Contain("this.alphaProp = new OverridableSerializedProperty(property, \"alpha\");"));
            Assert.That(content, Does.Contain("this.baseColorProp = new OverridableSerializedProperty(property, \"baseColor\");"));
            Assert.That(content, Does.Contain("this.Properties = new OverridableSerializedProperty[]"));
        }

        // ===== RemoveInvalidCharacters =====

        [Test]
        public void RemoveInvalidCharacters_RemovesSpacesAndDashes()
        {
            // Act & Assert
            Assert.That(MaterialToPlayableGenerator.RemoveInvalidCharacters("Shadow Control"), Is.EqualTo("ShadowControl"));
            Assert.That(MaterialToPlayableGenerator.RemoveInvalidCharacters("High-Contrast"), Is.EqualTo("HighContrast"));
            Assert.That(MaterialToPlayableGenerator.RemoveInvalidCharacters("A/B/C"), Is.EqualTo("ABC"));
            Assert.That(MaterialToPlayableGenerator.RemoveInvalidCharacters("NoChange"), Is.EqualTo("NoChange"));
        }

        // ===== ToVariableName =====

        [Test]
        public void ToVariableName_WithoutPrefix_LowercasesFirstChar()
        {
            // Act & Assert
            Assert.That(MaterialToPlayableGenerator.ToVariableName("_EmissionColor"), Is.EqualTo("emissionColor"));
            Assert.That(MaterialToPlayableGenerator.ToVariableName("_Alpha"), Is.EqualTo("alpha"));
        }

        [Test]
        public void ToVariableName_WithPrefix_UppercasesFirstChar()
        {
            // Act & Assert
            Assert.That(MaterialToPlayableGenerator.ToVariableName("_EmissionColor", "default"), Is.EqualTo("defaultEmissionColor"));
            Assert.That(MaterialToPlayableGenerator.ToVariableName("_Alpha", "blended"), Is.EqualTo("blendedAlpha"));
        }
    }
}
