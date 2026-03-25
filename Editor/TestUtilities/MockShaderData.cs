using System.Collections.Generic;

using UnityEngine;

using IsuzuToonShader2.Editor.Automation.ShaderCodeGenerator;

namespace IsuzuToonShader2.Editor.Tests.TestUtilities
{
    internal static class MockShaderData
    {
        private static Shader GetFallbackShader()
        {
            // ITS2のシェーダーがなくてもテスト可能なようにフォールバック
            var shader = Shader.Find("IsuzuToonShader2/ToonLitCharacter_Base");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            return shader;
        }

        public static ShaderData Create(List<ShaderProperty> properties, string shaderName = null)
        {
            var shader = shaderName != null ? Shader.Find(shaderName) : GetFallbackShader();
            var data = new ShaderData(shader, null, null, null, true);
            data.Properties.AddRange(properties);
            return data;
        }

        public static ShaderData CreateWithTemplates(List<ShaderProperty> properties)
        {
            var shader = GetFallbackShader();

            // テンプレートは TextAsset が必要だが、テスト用に null を許容する生成器のみで使用
            var data = new ShaderData(shader, null, null, null, true);
            data.Properties.AddRange(properties);
            return data;
        }

        public static List<ShaderProperty> CreateEmissionGroupProperties()
        {
            return new List<ShaderProperty>
            {
                ShaderPropertyBuilder.Float("_UseEmission", "Emission"),
                ShaderPropertyBuilder.Color("_EmissionColor", "Emission"),
                ShaderPropertyBuilder.Texture("_EmissionMap", "Emission"),
            };
        }

        public static List<ShaderProperty> CreateMultiGroupProperties()
        {
            return new List<ShaderProperty>
            {
                // Surface Options グループ
                ShaderPropertyBuilder.Float("_Surface", "Surface Options"),
                ShaderPropertyBuilder.Float("_Blend", "Surface Options"),
                ShaderPropertyBuilder.Float("_Cull", "Surface Options"),

                // Main Color グループ
                ShaderPropertyBuilder.Color("_BaseColor", "Main Color"),
                ShaderPropertyBuilder.Texture("_MainTex", "Main Color"),

                // Shadow Control グループ
                ShaderPropertyBuilder.Float("_ShadowStep", "Shadow Control"),
                ShaderPropertyBuilder.Range("_ShadowFeather", "Shadow Control"),
                ShaderPropertyBuilder.Color("_ShadowColor", "Shadow Control"),

                // Emission グループ
                ShaderPropertyBuilder.Float("_UseEmission", "Emission"),
                ShaderPropertyBuilder.Color("_EmissionColor", "Emission"),
                ShaderPropertyBuilder.Texture("_EmissionMap", "Emission"),
            };
        }

        public static List<ShaderProperty> CreateAllTypeProperties()
        {
            return new List<ShaderProperty>
            {
                ShaderPropertyBuilder.Float("_FloatProp", "TestGroup"),
                ShaderPropertyBuilder.Range("_RangeProp", "TestGroup"),
                ShaderPropertyBuilder.Color("_ColorProp", "TestGroup"),
                ShaderPropertyBuilder.Vector("_VectorProp", "TestGroup"),
                ShaderPropertyBuilder.Int("_IntProp", "TestGroup"),
                ShaderPropertyBuilder.Texture("_TexProp", "TestGroup"),
            };
        }
    }
}
