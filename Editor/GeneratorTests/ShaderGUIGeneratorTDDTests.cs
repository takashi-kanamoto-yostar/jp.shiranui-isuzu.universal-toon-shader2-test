using System.Collections.Generic;
using NUnit.Framework;
using IsuzuToonShader2.Editor.Automation.ShaderCodeGenerator;
using IsuzuToonShader2.Editor.Tests.TestUtilities;

namespace IsuzuToonShader2.Editor.Tests.GeneratorTests
{
    /// <summary>
    /// TDD tests for ShaderGUIGenerator.GenerateContent focusing on output content verification
    /// </summary>
    [TestFixture]
    public class ShaderGUIGeneratorTDDTests
    {
        private ShaderGUIGenerator generator;

        [SetUp]
        public void Setup()
        {
            this.generator = new ShaderGUIGenerator();
        }

        [Test]
        public void GenerateContent_WithMultipleGroups_ProducesExpandableEnum()
        {
            // Arrange
            var properties = MockShaderData.CreateMultiGroupProperties();
            var shaderData = MockShaderData.Create(properties);

            // Act
            var content = this.generator.GenerateContent(shaderData);

            // Assert
            Assert.That(content, Does.Contain("[Flags]"));
            Assert.That(content, Does.Contain("private enum Expandable"));
            Assert.That(content, Does.Contain("SurfaceOptions"));
            Assert.That(content, Does.Contain("MainColor"));
            Assert.That(content, Does.Contain("ShadowControl"));
            Assert.That(content, Does.Contain("Emission"));
            Assert.That(content, Does.Contain("= 1 << 0,"));
            Assert.That(content, Does.Contain("= 1 << 1,"));
            Assert.That(content, Does.Contain("= 1 << 2,"));
            Assert.That(content, Does.Contain("= 1 << 3,"));
        }

        [Test]
        public void GenerateContent_WithMultipleGroups_ProducesHeaderScopeList()
        {
            // Arrange - 4 groups: Surface Options, Main Color, Shadow Control, Emission
            // Second-to-last is "Shadow Control" (index 2), so it should be excluded
            var properties = MockShaderData.CreateMultiGroupProperties();
            var shaderData = MockShaderData.Create(properties);

            // Act
            var content = this.generator.GenerateContent(shaderData);

            // Assert
            Assert.That(content, Does.Contain("MaterialHeaderScopeList"));
            Assert.That(content, Does.Contain("uint.MaxValue & ~(uint)Expandable.ShadowControl"));
        }

        [Test]
        public void GenerateContent_ProducesInitializePropertiesMethod()
        {
            // Arrange
            var properties = MockShaderData.CreateMultiGroupProperties();
            var shaderData = MockShaderData.Create(properties);

            // Act
            var content = this.generator.GenerateContent(shaderData);

            // Assert
            Assert.That(content, Does.Contain("private void InitializeProperties(MaterialProperty[] properties)"));
            Assert.That(content, Does.Contain("this.surfaceOptionsProperties"));
            Assert.That(content, Does.Contain("new GroupProperty.SurfaceOptionsProperties(properties)"));
            Assert.That(content, Does.Contain("this.mainColorProperties"));
            Assert.That(content, Does.Contain("new GroupProperty.MainColorProperties(properties)"));
            Assert.That(content, Does.Contain("this.shadowControlProperties"));
            Assert.That(content, Does.Contain("new GroupProperty.ShadowControlProperties(properties)"));
            Assert.That(content, Does.Contain("this.emissionProperties"));
            Assert.That(content, Does.Contain("new GroupProperty.EmissionProperties(properties)"));
        }

        [Test]
        public void GenerateContent_ProducesStylesClass()
        {
            // Arrange
            var properties = MockShaderData.CreateMultiGroupProperties();
            var shaderData = MockShaderData.Create(properties);

            // Act
            var content = this.generator.GenerateContent(shaderData);

            // Assert — group title GUIContent entries
            Assert.That(content, Does.Contain("protected class Styles"));
            Assert.That(content, Does.Contain("SurfaceOptionsTitle"));
            Assert.That(content, Does.Contain("TrTextContent(\"Surface Options\""));
            Assert.That(content, Does.Contain("MainColorTitle"));
            Assert.That(content, Does.Contain("TrTextContent(\"Main Color\""));
            Assert.That(content, Does.Contain("ShadowControlTitle"));
            Assert.That(content, Does.Contain("TrTextContent(\"Shadow Control\""));
            Assert.That(content, Does.Contain("EmissionTitle"));
            Assert.That(content, Does.Contain("TrTextContent(\"Emission\""));

            // Assert — individual property GUIContent entries (leading underscore stripped)
            Assert.That(content, Does.Contain("public static readonly GUIContent Surface"));
            Assert.That(content, Does.Contain("public static readonly GUIContent BaseColor"));
            Assert.That(content, Does.Contain("public static readonly GUIContent ShadowStep"));
            Assert.That(content, Does.Contain("public static readonly GUIContent UseEmission"));
        }

        [Test]
        public void GenerateContent_WithHLSLOnlyProperty_ExcludesFromOutput()
        {
            // Arrange
            var properties = new List<ShaderProperty>
            {
                ShaderPropertyBuilder.Float("_VisibleProp", "TestGroup"),
                ShaderPropertyBuilder.HLSLOnly("_HiddenProp", "TestGroup"),
            };
            var shaderData = MockShaderData.Create(properties);

            // Act
            var content = this.generator.GenerateContent(shaderData);

            // Assert
            Assert.That(content, Does.Contain("VisibleProp"));
            Assert.That(content, Does.Not.Contain("HiddenProp"));
        }

        [Test]
        public void GenerateContent_GroupNamesWithSpaces_AreFormatted()
        {
            // Arrange
            var properties = new List<ShaderProperty>
            {
                ShaderPropertyBuilder.Float("_Prop1", "Surface Options"),
                ShaderPropertyBuilder.Float("_Prop2", "Shadow Control"),
            };
            var shaderData = MockShaderData.Create(properties);

            // Act
            var content = this.generator.GenerateContent(shaderData);

            // Assert — enum entries have no spaces
            Assert.That(content, Does.Contain("SurfaceOptions"));
            Assert.That(content, Does.Contain("ShadowControl"));

            // Assert — property field declarations use space-stripped names
            Assert.That(content, Does.Contain("GroupProperty.SurfaceOptionsProperties"));
            Assert.That(content, Does.Contain("GroupProperty.ShadowControlProperties"));

            // Assert — Styles titles preserve the original display name with spaces
            Assert.That(content, Does.Contain("TrTextContent(\"Surface Options\""));
            Assert.That(content, Does.Contain("TrTextContent(\"Shadow Control\""));
        }
    }
}
