
using System;
using System.IO;
using NUnit.Framework;
using IsuzuToonShader2.Editor.Automation.ShaderCodeGenerator;
using IsuzuToonShader2.Editor.Tests.TestUtilities;

namespace IsuzuToonShader2.Editor.Tests.GeneratorTests
{
    /// <summary>
    /// Tests for the MaterialPropertyGenerator class
    /// </summary>
    [TestFixture]
    public class MaterialPropertyGeneratorTests
    {
        private MaterialPropertyGenerator generator;
        private ShaderData testShaderData;
        private string tempFilePath;

        [SetUp]
        public void Setup()
        {
            this.generator = new MaterialPropertyGenerator();
            this.testShaderData = TestShaderFactory.CreateTestShaderData();
            this.tempFilePath = Path.Combine(Path.GetTempPath(), "TestMaterialProperties.cs");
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
            Assert.IsTrue(content.Contains("internal static class"), "Missing static class declaration");
            Assert.IsTrue(content.Contains("public static readonly string"), "Missing property string constants");
            Assert.IsTrue(content.Contains("ShaderPropertyDefaultValues"), "Missing default values class");
            Assert.IsTrue(content.Contains("GetDefaultValue"), "Missing GetDefaultValue method");
            Assert.IsTrue(content.Contains("ShaderKeywordStrings"), "Missing shader keyword strings class");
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
            Assert.AreEqual("Material Properties", this.generator.DisplayName);
        }
    }
}
