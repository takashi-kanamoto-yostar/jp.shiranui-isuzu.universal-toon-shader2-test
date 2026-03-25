using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using IsuzuToonShader2.Editor.Automation.ShaderCodeGenerator;
using IsuzuToonShader2.Editor.Tests.TestUtilities;
using ShaderData = IsuzuToonShader2.Editor.Automation.ShaderCodeGenerator.ShaderData;

namespace IsuzuToonShader2.Editor.Tests.GeneratorTests
{
    /// <summary>
    /// Tests for the GroupPropertyGenerator class
    /// </summary>
    [TestFixture]
    public class GroupPropertyGeneratorTests
    {
        // 既存のメンバー変数はそのまま
        private GroupPropertyGenerator generator;
        private ShaderData testShaderData;
        private string tempFilePath;

        [SetUp]
        public void Setup()
        {
            this.generator = new GroupPropertyGenerator();
            this.testShaderData = TestShaderFactory.CreateTestShaderData();

            // Ensure we have at least one property with a group
            var testProperty = TestShaderFactory.CreateTestShaderProperty();
            this.testShaderData.Properties.Add(testProperty);

            this.tempFilePath = Path.Combine(Path.GetTempPath(), "TestGroupProperty.cs");
        }

        [TearDown]
        public void TearDown()
        {
            // Clean up temporary file
            if (File.Exists(this.tempFilePath))
            {
                File.Delete(this.tempFilePath);
            }
        }

        // 既存のテストは省略...

        [Test]
        public void Generate_WithOptionsGroup_IncludesOptionsGroup()
        {
            // Arrange
            // Add a property with the Options group
            var optionsProperty = new ShaderProperty(
                ShaderUtil.ShaderPropertyType.Float,
                "_ZWrite",
                1,
                null,
                "Options",  // Options group
                null
            );

            // Add another property with the Options group to ensure multiple properties
            var optionsProperty2 = new ShaderProperty(
                ShaderUtil.ShaderPropertyType.Float,
                "_Cull",
                1,
                null,
                "Options",  // Options group
                null
            );

            this.testShaderData.Properties.Add(optionsProperty);
            this.testShaderData.Properties.Add(optionsProperty2);

            // Act
            this.generator.Generate(this.testShaderData, this.tempFilePath);

            // Assert
            Assert.IsTrue(File.Exists(this.tempFilePath), "C# file was not created");

            var content = File.ReadAllText(this.tempFilePath);

            // Check for Options group class
            Assert.IsTrue(content.Contains("internal class OptionsProperties"), "Missing Options group class");
            Assert.IsTrue(content.Contains("this.RegisterProperty(ShaderProperty.ZWrite)"), "Missing ZWrite property registration");
            Assert.IsTrue(content.Contains("this.RegisterProperty(ShaderProperty.Cull)"), "Missing Cull property registration");
        }

        [Test]
        public void Generate_WithAllRealShaderGroups_IncludesAllGroups()
        {
            // Arrange
            // Create a list of all expected groups from a real shader
            var expectedGroups = new[]
            {
                "Surface Options",
                "Transparent",
                "Main Color",
                "ShadowControl Dual",
                "Shadow Control Ramp",
                "Shadow Control Common",
                "Color Adjustment",
                "Lightmap",
                "Normal Map",
                "Occlusion",
                "Specular",
                "Metallic",
                "Rim",
                "Translucency",
                "Emission",
                "Light",
                "Post Process",
                "Wind",
                "Options"
            };

            // Act
            var content = this.generator.GenerateContent(this.testShaderData);

            // Check for each group class
            foreach (var group in expectedGroups)
            {
                var sanitizedGroup = group.Replace(" ", "");
                Assert.IsTrue(content.Contains($"internal class {sanitizedGroup}Properties"),
                    $"Missing {sanitizedGroup} group class");

                Assert.IsTrue(content.Contains($"this.RegisterProperty(ShaderProperty.{sanitizedGroup}Property)"),
                    $"Missing {sanitizedGroup}Property registration");
            }
        }

        [Test]
        public void Generate_WithRealShader_IncludesOptionsGroup()
        {
            // Arrange
            // Try to use the actual ToonLitLeaf shader if available
            var realShader = Shader.Find("IsuzuToonShader2/ToonLitLeaf");
            if (realShader == null)
            {
                Assert.Inconclusive("IsuzuToonShader2/ToonLitLeaf shader not found for testing");
                return;
            }

            var realShaderData = new ShaderData(
                realShader,
                null,
                null,
                null,
                true
            );

            // Extract the actual properties
            realShaderData.Properties.AddRange(
                ShaderPropertyExtractor.ExtractShaderProperties(realShader, false, false)
            );

            // Act
            this.generator.Generate(realShaderData, this.tempFilePath);

            // Assert
            Assert.IsTrue(File.Exists(this.tempFilePath), "C# file was not created");

            var content = File.ReadAllText(this.tempFilePath);

            // Check for Options group class
            Assert.IsTrue(content.Contains("internal class OptionsProperties"), "Missing Options group class");

            // Check for common options properties
            var optionsProperties = new[] { "ZWrite", "Cull", "ZTest", "BlendOp", "SrcBlend", "DstBlend" };
            foreach (var prop in optionsProperties)
            {
                var found = content.Contains($"this.RegisterProperty(ShaderProperty.{prop})");
                if (!found)
                {
                    // If not found, check what groups are actually present
                    var groups = realShaderData.Properties
                        .Where(p => !string.IsNullOrEmpty(p.GroupName))
                        .Select(p => p.GroupName)
                        .Distinct()
                        .ToList();

                    Assert.Fail($"Missing {prop} property registration. Found groups: {string.Join(", ", groups)}");
                }
            }
        }
    }
}
