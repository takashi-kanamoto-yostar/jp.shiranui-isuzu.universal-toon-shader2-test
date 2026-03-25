
using System;
using System.IO;
using NUnit.Framework;
using IsuzuToonShader2.Editor.Automation.ShaderCodeGenerator;
using IsuzuToonShader2.Editor.Tests.TestUtilities;

namespace IsuzuToonShader2.Editor.Tests.GeneratorTests
{
    /// <summary>
    /// Tests for the ShaderGUIGenerator class
    /// </summary>
    [TestFixture]
    public class ShaderGUIGeneratorTests
    {
        private ShaderGUIGenerator generator;
        private ShaderData testShaderData;
        private string tempFilePath;

        [SetUp]
        public void Setup()
        {
            this.generator = new ShaderGUIGenerator();
            this.testShaderData = TestShaderFactory.CreateTestShaderData();

            // Ensure we have at least one property with a group
            var testProperty = TestShaderFactory.CreateTestShaderProperty();
            this.testShaderData.Properties.Add(testProperty);

            this.tempFilePath = Path.Combine(Path.GetTempPath(), "TestShaderGUI.cs");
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

        [Test]
        public void Generate_WithValidData_CreatesCSFile()
        {
            // Act
            this.generator.Generate(this.testShaderData, this.tempFilePath);

            // Assert
            Assert.IsTrue(File.Exists(this.tempFilePath), "C# file was not created");

            var content = File.ReadAllText(this.tempFilePath);

            // Check for essential C# content
            Assert.IsTrue(content.Contains("namespace IsuzuToonShader2.Editor.Materials"), "Missing namespace declaration");
            Assert.IsTrue(content.Contains("public partial class"), "Missing partial class declaration");
            Assert.IsTrue(content.Contains("enum Expandable"), "Missing Expandable enum");
            Assert.IsTrue(content.Contains("MaterialHeaderScopeList"), "Missing MaterialHeaderScopeList");
            Assert.IsTrue(content.Contains("protected override IShaderPropertyDefaultValues DefaultValues"), "Missing DefaultValues property");
            Assert.IsTrue(content.Contains("private void InitializeProperties"), "Missing InitializeProperties method");
            Assert.IsTrue(content.Contains("protected class Styles"), "Missing Styles class");

            // Verify our test group is in the file
            Assert.IsTrue(content.Contains("TestGroup"), "Missing test group reference");
        }

        [Test]
        public void Generate_WithNullShaderData_ThrowsArgumentException()
        {
            // Assert
            Assert.Throws<ArgumentException>(() => this.generator.Generate(null, this.tempFilePath));
        }

        [Test]
        public void Generate_WithEmptyOutputPath_ThrowsArgumentException()
        {
            // Assert
            Assert.Throws<ArgumentException>(() => this.generator.Generate(this.testShaderData, string.Empty));
        }

        [Test]
        public void DisplayName_ReturnsCorrectValue()
        {
            // Assert
            Assert.AreEqual("Shader GUI", this.generator.DisplayName);
        }

        [Test]
        public void Generate_WithNoGroups_CreatesMinimalFile()
        {
            // Arrange
            var noGroupsData = TestShaderFactory.CreateTestShaderData();

            // Remove all properties with groups
            noGroupsData.Properties.RemoveAll(p => !string.IsNullOrEmpty(p.GroupName));

            // Act
            this.generator.Generate(noGroupsData, this.tempFilePath);

            // Assert
            Assert.IsTrue(File.Exists(this.tempFilePath), "C# file was not created");

            var content = File.ReadAllText(this.tempFilePath);

            // Check for minimal content
            Assert.IsTrue(content.Contains("namespace IsuzuToonShader2.Editor.Materials"), "Missing namespace declaration");
            Assert.IsTrue(content.Contains("public partial class"), "Missing partial class declaration");
            Assert.IsTrue(content.Contains("enum Expandable"), "Missing Expandable enum");

            // The enum should be nearly empty
            var enumIndex = content.IndexOf("enum Expandable");
            var enumContent = content.Substring(enumIndex, content.IndexOf("}", enumIndex) - enumIndex);
            Assert.Less(enumContent.Split('\n').Length, 5, "Expandable enum has too many entries for no groups");
        }
    }
}
