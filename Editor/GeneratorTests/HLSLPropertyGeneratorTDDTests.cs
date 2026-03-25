using System.Collections.Generic;
using NUnit.Framework;
using IsuzuToonShader2.Editor.Automation.ShaderCodeGenerator;
using IsuzuToonShader2.Editor.Tests.TestUtilities;

namespace IsuzuToonShader2.Editor.Tests.GeneratorTests
{
    /// <summary>
    /// TDD tests for HLSLPropertyGenerator.GenerateContent focusing on output content verification
    /// </summary>
    [TestFixture]
    public class HLSLPropertyGeneratorTDDTests
    {
        private HLSLPropertyGenerator generator;

        [SetUp]
        public void Setup()
        {
            this.generator = new HLSLPropertyGenerator();
        }

        [Test]
        public void GenerateContent_ProducesIncludeGuards()
        {
            // Arrange
            var properties = MockShaderData.CreateAllTypeProperties();
            var shaderData = MockShaderData.Create(properties);
            var shaderName = shaderData.TargetShader.name;
            var expectedGuard = $"ITS2_{shaderName.Replace('/', '_').ToUpperInvariant()}_PROPERTY_INCLUDED";

            // Act
            var content = this.generator.GenerateContent(shaderData);

            // Assert
            Assert.That(content, Does.Contain($"#ifndef {expectedGuard}"));
            Assert.That(content, Does.Contain($"#define {expectedGuard}"));
            Assert.That(content, Does.Contain("#endif"));
        }

        [Test]
        public void GenerateContent_ProducesCBUFFER()
        {
            // Arrange
            var properties = new List<ShaderProperty>
            {
                ShaderPropertyBuilder.Float("_FloatProp", "TestGroup"),
                ShaderPropertyBuilder.Color("_ColorProp", "TestGroup"),
                ShaderPropertyBuilder.Vector("_VectorProp", "TestGroup"),
                ShaderPropertyBuilder.Int("_IntProp", "TestGroup"),
                ShaderPropertyBuilder.Range("_RangeProp", "TestGroup"),
            };
            var shaderData = MockShaderData.Create(properties);

            // Act
            var content = this.generator.GenerateContent(shaderData);

            // Assert
            Assert.That(content, Does.Contain("CBUFFER_START(UnityPerMaterial)"));
            Assert.That(content, Does.Contain("CBUFFER_END"));
            Assert.That(content, Does.Contain("float  _FloatProp;"));
            Assert.That(content, Does.Contain("float4 _ColorProp;"));
            Assert.That(content, Does.Contain("float4 _VectorProp;"));
            Assert.That(content, Does.Contain("float  _IntProp;"));
            Assert.That(content, Does.Contain("float  _RangeProp;"));
        }

        [Test]
        public void GenerateContent_TextureWithScaleOffset_ProducesSTMetadata()
        {
            // Arrange
            var properties = new List<ShaderProperty>
            {
                ShaderPropertyBuilder.Texture("_MainTex", "TestGroup", noScaleOffset: false),
            };
            var shaderData = MockShaderData.Create(properties);

            // Act
            var content = this.generator.GenerateContent(shaderData);

            // Assert
            Assert.That(content, Does.Contain("float4 _MainTex_ST;"));
            Assert.That(content, Does.Contain("float4 _MainTex_TexelSize;"));
            Assert.That(content, Does.Contain("float4 _MainTex_MipInfo;"));
        }

        [Test]
        public void GenerateContent_TextureWithNoScaleOffset_SkipsSTMetadata()
        {
            // Arrange
            var properties = new List<ShaderProperty>
            {
                ShaderPropertyBuilder.Texture("_BumpMap", "TestGroup", noScaleOffset: true),
            };
            var shaderData = MockShaderData.Create(properties);

            // Act
            var content = this.generator.GenerateContent(shaderData);

            // Assert
            Assert.That(content, Does.Not.Contain("_BumpMap_ST;"));
            Assert.That(content, Does.Not.Contain("_BumpMap_TexelSize;"));
            Assert.That(content, Does.Not.Contain("_BumpMap_MipInfo;"));
        }

        [Test]
        public void GenerateContent_ProducesDOTSInstancing()
        {
            // Arrange
            var properties = new List<ShaderProperty>
            {
                ShaderPropertyBuilder.Float("_Metallic", "TestGroup"),
                ShaderPropertyBuilder.Color("_BaseColor", "TestGroup"),
            };
            var shaderData = MockShaderData.Create(properties);

            // Act
            var content = this.generator.GenerateContent(shaderData);

            // Assert
            Assert.That(content, Does.Contain("#ifdef UNITY_DOTS_INSTANCING_ENABLED"));
            Assert.That(content, Does.Contain("UNITY_DOTS_INSTANCING_START(MaterialPropertyMetadata)"));
            Assert.That(content, Does.Contain("UNITY_DOTS_INSTANCED_PROP(float , _Metallic)"));
            Assert.That(content, Does.Contain("UNITY_DOTS_INSTANCED_PROP(float4, _BaseColor)"));
            Assert.That(content, Does.Contain("UNITY_DOTS_INSTANCING_END(MaterialPropertyMetadata)"));
            Assert.That(content, Does.Contain("#define _Metallic"));
            Assert.That(content, Does.Contain("UNITY_ACCESS_DOTS_INSTANCED_PROP_WITH_DEFAULT(float , _Metallic)"));
        }

        [Test]
        public void GenerateContent_ProducesTexture2DAndSampler()
        {
            // Arrange
            var properties = new List<ShaderProperty>
            {
                ShaderPropertyBuilder.Texture("_MainTex", "TestGroup"),
            };
            var shaderData = MockShaderData.Create(properties);

            // Act
            var content = this.generator.GenerateContent(shaderData);

            // Assert
            Assert.That(content, Does.Contain("TEXTURE2D(_MainTex);"));
            Assert.That(content, Does.Contain("SAMPLER(sampler_MainTex);"));
            Assert.That(content, Does.Contain("SAMPLER(sampler_linear_clamp);"));
            Assert.That(content, Does.Contain("SAMPLER(sampler_linear_repeat);"));
        }

        [Test]
        public void GenerateContent_HLSLIgnoreProperty_IsExcluded()
        {
            // Arrange
            var properties = new List<ShaderProperty>
            {
                ShaderPropertyBuilder.Float("_VisibleProp", "TestGroup"),
                ShaderPropertyBuilder.HLSLIgnore("_IgnoredProp", "TestGroup"),
            };
            var shaderData = MockShaderData.Create(properties);

            // Act
            var content = this.generator.GenerateContent(shaderData);

            // Assert
            Assert.That(content, Does.Contain("_VisibleProp"));
            Assert.That(content, Does.Not.Contain("_IgnoredProp"));
        }

        [Test]
        public void GenerateContent_TextureWithSamplerRef_OmitsSampler()
        {
            // Arrange — texture with TexturePropertyName set shares another texture's sampler
            var properties = new List<ShaderProperty>
            {
                ShaderPropertyBuilder.Texture("_MainTex", "TestGroup"),
                ShaderPropertyBuilder.Texture("_DetailTex", "TestGroup", texturePropertyName: "_MainTex"),
            };
            var shaderData = MockShaderData.Create(properties);

            // Act
            var content = this.generator.GenerateContent(shaderData);

            // Assert — _MainTex gets both TEXTURE2D and SAMPLER
            Assert.That(content, Does.Contain("TEXTURE2D(_MainTex);"));
            Assert.That(content, Does.Contain("SAMPLER(sampler_MainTex);"));

            // Assert — _DetailTex gets TEXTURE2D only, no SAMPLER
            Assert.That(content, Does.Contain("TEXTURE2D(_DetailTex);"));
            Assert.That(content, Does.Not.Contain("SAMPLER(sampler_DetailTex);"));
        }
    }
}
