using UnityEditor;

using IsuzuToonShader2.Editor.Automation.ShaderCodeGenerator;

namespace IsuzuToonShader2.Editor.Tests.TestUtilities
{
    internal static class ShaderPropertyBuilder
    {
        public static ShaderProperty Float(string name, string group = null, string generatorType = null)
        {
            return new ShaderProperty(
                ShaderUtil.ShaderPropertyType.Float,
                name,
                1,
                GroupName: group,
                GeneratorType: generatorType);
        }

        public static ShaderProperty Range(string name, string group = null)
        {
            return new ShaderProperty(
                ShaderUtil.ShaderPropertyType.Range,
                name,
                1,
                GroupName: group);
        }

        public static ShaderProperty Color(string name, string group = null)
        {
            return new ShaderProperty(
                ShaderUtil.ShaderPropertyType.Color,
                name,
                4,
                GroupName: group);
        }

        public static ShaderProperty Vector(string name, string group = null)
        {
            return new ShaderProperty(
                ShaderUtil.ShaderPropertyType.Vector,
                name,
                4,
                GroupName: group);
        }

        public static ShaderProperty Texture(string name, string group = null, bool noScaleOffset = false, string texturePropertyName = null)
        {
            return new ShaderProperty(
                ShaderUtil.ShaderPropertyType.TexEnv,
                name,
                2,
                TexturePropertyName: texturePropertyName,
                GroupName: group,
                HasNoScaleOffset: noScaleOffset);
        }

        public static ShaderProperty Int(string name, string group = null)
        {
            return new ShaderProperty(
                ShaderUtil.ShaderPropertyType.Int,
                name,
                1,
                GroupName: group);
        }

        public static ShaderProperty HLSLOnly(string name, string group = null)
        {
            return new ShaderProperty(
                ShaderUtil.ShaderPropertyType.Float,
                name,
                1,
                GroupName: group,
                IsHLSLOnly: true);
        }

        public static ShaderProperty GlobalTexture(string name, string group = null, bool noScaleOffset = false)
        {
            return new ShaderProperty(
                ShaderUtil.ShaderPropertyType.TexEnv,
                name,
                2,
                GroupName: group,
                IsGlobalTexture: true,
                HasNoScaleOffset: noScaleOffset);
        }

        public static ShaderProperty HLSLIgnore(string name, string group = null)
        {
            return new ShaderProperty(
                ShaderUtil.ShaderPropertyType.Float,
                name,
                1,
                GroupName: group,
                IsHLSLIgnore: true);
        }
    }
}
