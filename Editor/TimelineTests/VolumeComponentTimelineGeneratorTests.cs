using System;

using NUnit.Framework;

using IsuzuToonShader2.Editor.Automation.PostProcessTimelineGenerator;

namespace IsuzuToonShader2.Editor.Tests.TimelineTests
{
    [TestFixture]
    public class VolumeComponentTimelineGeneratorTests
    {
        private Type sharpenType;
        private Type bloomType;

        [SetUp]
        public void Setup()
        {
            this.sharpenType = typeof(IsuzuToonShader2.Overrides.Sharpen);
            this.bloomType = typeof(IsuzuToonShader2.Overrides.Bloom);
        }

        // ===== GeneratePlayableBehaviourContent =====

        [Test]
        public void GenerateBehaviourContent_ProducesFieldsForVolumeParameters()
        {
            // Act
            var content = VolumeComponentPlayableGenerator.GeneratePlayableBehaviourContent(this.sharpenType);

            // Assert
            Assert.That(content, Does.Contain($"namespace IsuzuToonShader2.Timeline.PostProcessing.{this.sharpenType.Name}Track"));
            Assert.That(content, Does.Contain($"public class {this.sharpenType.Name}Behaviour : PlayableBehaviour"));
            Assert.That(content, Does.Contain("public float"));
        }

        [Test]
        public void GenerateBehaviourContent_ProducesOverrideFlags()
        {
            // Act
            var content = VolumeComponentPlayableGenerator.GeneratePlayableBehaviourContent(this.sharpenType);

            // Assert
            Assert.That(content, Does.Contain("[NotKeyable] public bool overridable"));
            Assert.That(content, Does.Match(@"\[NotKeyable\] public bool overridable[A-Z]"));
        }

        // ===== GenerateClipContent =====

        [Test]
        public void GenerateClipContent_ProducesClipCapsBlending()
        {
            // Act
            var content = VolumeComponentPlayableGenerator.GenerateClipContent(this.sharpenType);

            // Assert
            Assert.That(content, Does.Contain("ClipCaps clipCaps => ClipCaps.Blending;"));
            Assert.That(content, Does.Contain($"ScriptPlayable<{this.sharpenType.Name}Behaviour>.Create"));
            Assert.That(content, Does.Contain($"public class {this.sharpenType.Name}Clip : PlayableAsset, ITimelineClipAsset"));
        }

        // ===== GenerateMixerBehaviourContent =====

        [Test]
        public void GenerateMixerContent_ProducesProcessFrame()
        {
            // Act
            var content = VolumeComponentPlayableGenerator.GenerateMixerBehaviourContent(this.sharpenType);

            // Assert
            Assert.That(content, Does.Contain("public override void ProcessFrame(Playable playable, FrameData info, object playerData)"));
            Assert.That(content, Does.Contain("var trackBinding = playerData as Volume;"));
            Assert.That(content, Does.Contain("totalWeight"));
            Assert.That(content, Does.Contain("Mathf.Lerp").Or.Contain("Color.Lerp"));
        }

        [Test]
        public void GenerateMixerContent_ProducesOnPlayableDestroy()
        {
            // Act
            var content = VolumeComponentPlayableGenerator.GenerateMixerBehaviourContent(this.sharpenType);

            // Assert
            Assert.That(content, Does.Contain("public override void OnPlayableDestroy(Playable playable)"));
            Assert.That(content, Does.Contain("this.firstFrameHappened = false;"));
            Assert.That(content, Does.Contain($"if (this.{this.sharpenType.Name.ToLower()} == null) return;"));
        }

        // ===== GenerateTrackContent =====

        [Test]
        public void GenerateTrackContent_ProducesVolumeBindingType()
        {
            // Act
            var content = VolumeComponentPlayableGenerator.GenerateTrackContent(this.sharpenType);

            // Assert
            Assert.That(content, Does.Contain("[TrackBindingType(typeof(Volume))]"));
            Assert.That(content, Does.Contain($"[TrackClipType(typeof({this.sharpenType.Name}Clip))]"));
            Assert.That(content, Does.Contain($"public class {this.sharpenType.Name}Track : TrackAsset"));
        }

        // ===== GenerateDrawerContent =====

        [Test]
        public void GenerateDrawerContent_RegistersProperties()
        {
            // Act
            var content = VolumeComponentPlayableGenerator.GenerateDrawerContent(this.sharpenType);

            // Assert
            Assert.That(content, Does.Contain("private OverridableSerializedProperty"));
            Assert.That(content, Does.Contain("protected override void RegisterProperties(SerializedProperty property)"));
            Assert.That(content, Does.Contain("new OverridableSerializedProperty(property,"));
            Assert.That(content, Does.Contain("this.Properties = new OverridableSerializedProperty[]"));
        }

        // ===== TypeToPrimitiveName =====

        [Test]
        public void TypeToPrimitiveName_SingleToFloat()
        {
            // Act
            var result = VolumeComponentPlayableGenerator.TypeToPrimitiveName(typeof(float));

            // Assert
            Assert.That(result, Is.EqualTo("float"));
        }

        [Test]
        public void TypeToPrimitiveName_Int32ToInt()
        {
            // Act
            var result = VolumeComponentPlayableGenerator.TypeToPrimitiveName(typeof(int));

            // Assert
            Assert.That(result, Is.EqualTo("int"));
        }

        [Test]
        public void TypeToPrimitiveName_BooleanToBool()
        {
            // Act
            var result = VolumeComponentPlayableGenerator.TypeToPrimitiveName(typeof(bool));

            // Assert
            Assert.That(result, Is.EqualTo("bool"));
        }
    }
}
