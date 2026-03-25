
using System;
using System.IO;
using NUnit.Framework;
using IsuzuToonShader2.Editor.Automation.ShaderCodeGenerator;
using IsuzuToonShader2.Editor.Tests.TestUtilities;

namespace IsuzuToonShader2.Editor.Tests.GeneratorTests
{
    /// <summary>
    /// Tests for the HLSLPropertyGenerator class
    /// </summary>
    [TestFixture]
    public class HLSLPropertyGeneratorTests
    {
        private HLSLPropertyGenerator generator;
        private ShaderData testShaderData;
        private string tempFilePath;

        [SetUp]
        public void Setup()
        {
            this.generator = new HLSLPropertyGenerator();
            this.testShaderData = TestShaderFactory.CreateTestShaderData();
            this.tempFilePath = Path.Combine(Path.GetTempPath(), "TestHLSLProperties.hlsl");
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
        public void Generate_WithValidData_CreatesHLSLFile()
        {
            // Act
            this.generator.Generate(this.testShaderData, this.tempFilePath);

            // Assert
            Assert.IsTrue(File.Exists(this.tempFilePath), "HLSL file was not created");

            var content = File.ReadAllText(this.tempFilePath);

            // Check for essential HLSL content
            Assert.IsTrue(content.Contains("#ifndef"), "Missing include guard");
            Assert.IsTrue(content.Contains("#define"), "Missing include guard define");
            Assert.IsTrue(content.Contains("CBUFFER_START(UnityPerMaterial)"), "Missing CBUFFER_START");
            Assert.IsTrue(content.Contains("CBUFFER_END"), "Missing CBUFFER_END");
            Assert.IsTrue(content.Contains("#endif"), "Missing endif");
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
            Assert.AreEqual("HLSL Properties", this.generator.DisplayName);
        }
    }
}
