using UnityEditor;
using UnityEngine;
using IsuzuToonShader2.Editor.Automation.ShaderCodeGenerator;

namespace IsuzuToonShader2.Editor.Tests.TestUtilities
{
    /// <summary>
    /// Provides test shaders and test data for unit tests
    /// </summary>
    public static class TestShaderFactory
    {
        // Cached test shader instance
        private static Shader testShader;

        /// <summary>
        /// Gets a test shader for unit tests
        /// </summary>
        /// <returns>A shader instance for testing</returns>
        public static Shader GetTestShader()
        {
            if (testShader != null)
            {
                return testShader;
            }

            // Try to find a valid shader in the project
            testShader = Shader.Find("IsuzuToonShader2/ToonLitLeaf");

            if (testShader == null)
            {
                Debug.LogWarning("Test shader not found. Using default shader for tests.");
                testShader = Shader.Find("Universal Render Pipeline/Lit");
            }

            return testShader;
        }

        /// <summary>
        /// Creates a test ShaderData instance
        /// </summary>
        /// <returns>A ShaderData instance for testing</returns>
        internal static Automation.ShaderCodeGenerator.ShaderData CreateTestShaderData()
        {
            var shader = GetTestShader();
            var shaderData = new Automation.ShaderCodeGenerator.ShaderData(
                shader,
                null, // PropertyTemplate
                null, // GroupTemplate
                null, // ShaderGUITemplate
                true  // IsEnabled
            );

            // Add some test properties
            var properties = ShaderPropertyExtractor.ExtractShaderProperties(shader);
            shaderData.Properties.AddRange(properties);

            return shaderData;
        }

        /// <summary>
        /// Creates a test ShaderProperty instance
        /// </summary>
        /// <returns>A ShaderProperty instance for testing</returns>
        internal static ShaderProperty CreateTestShaderProperty()
        {
            return new ShaderProperty(
                ShaderUtil.ShaderPropertyType.Float,
                "_TestProperty",
                1,
                null,
                "TestGroup",
                null
            );
        }
    }

    /// <summary>
    /// Provides test data for unit tests
    /// </summary>
    public static class TestDataProvider
    {
        /// <summary>
        /// Gets sample shader attributes for testing
        /// </summary>
        /// <returns>An array of test attribute strings</returns>
        public static string[] GetSampleAttributes()
        {
            return new[]
            {
                "Group(TestGroup)",
                "TextureSampler(_MainTex)",
                "GeneratorType(float4)",
                "GeneratorIgnore",
                "GeneratorAlwaysInclude"
            };
        }
    }
}
