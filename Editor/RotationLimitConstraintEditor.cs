using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace KinematicSolver.Editor
{
    [CustomEditor(typeof(RotationLimitConstraint))]
    internal sealed class RotationLimitConstraintEditor : UnityEditor.Editor
    {
        // SerializedProperty references
        private SerializedProperty sourceTransformProp;
        private SerializedProperty weightProp;
        private SerializedProperty constraintAxesProp;
        private SerializedProperty rotationOffsetProp;
        private SerializedProperty constraintActiveProp;

        private SerializedProperty xMinAngleProp;
        private SerializedProperty xMaxAngleProp;
        private SerializedProperty yMinAngleProp;
        private SerializedProperty yMaxAngleProp;
        private SerializedProperty zMinAngleProp;
        private SerializedProperty zMaxAngleProp;

        // Min/max values for angle sliders
        private const float MIN_ANGLE = -180f;
        private const float MAX_ANGLE = 180f;

        // Foldout states
        private bool showBasicSettings = true;
        private bool showSourcesSettings = true;
        private bool showConstraintSettings = true;
        private bool showDebugInfo = false;

        // Private variables
        private float xMinAngle;
        private float xMaxAngle;
        private float yMinAngle;
        private float yMaxAngle;
        private float zMinAngle;
        private float zMaxAngle;

        private readonly JointAngularLimitHandle handle = new();

        private void OnEnable()
        {
            // Get references to serialized properties
            this.sourceTransformProp = this.serializedObject.FindProperty("sourceTransform");
            this.weightProp = this.serializedObject.FindProperty("weight");
            this.constraintAxesProp = this.serializedObject.FindProperty("constraintAxes");
            this.rotationOffsetProp = this.serializedObject.FindProperty("rotationOffset");
            this.constraintActiveProp = this.serializedObject.FindProperty("constraintActive");

            this.xMinAngleProp = this.serializedObject.FindProperty("xMinAngle");
            this.xMaxAngleProp = this.serializedObject.FindProperty("xMaxAngle");
            this.yMinAngleProp = this.serializedObject.FindProperty("yMinAngle");
            this.yMaxAngleProp = this.serializedObject.FindProperty("yMaxAngle");
            this.zMinAngleProp = this.serializedObject.FindProperty("zMinAngle");
            this.zMaxAngleProp = this.serializedObject.FindProperty("zMaxAngle");

            // Get min/max values
            this.xMinAngle = this.xMinAngleProp.floatValue;
            this.xMaxAngle = this.xMaxAngleProp.floatValue;
            this.yMinAngle = this.yMinAngleProp.floatValue;
            this.yMaxAngle = this.yMaxAngleProp.floatValue;
            this.zMinAngle = this.zMinAngleProp.floatValue;
            this.zMaxAngle = this.zMaxAngleProp.floatValue;
        }

        public override void OnInspectorGUI()
        {
            // Update serialized object
            this.serializedObject.Update();

            // Reset Button
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset to Initial Rotation"))
            {
                var constraint = (RotationLimitConstraint)this.target;
                constraint.ResetOrientation();
            }
            GUILayout.EndHorizontal();

            EditorGUILayout.Space(5);

            // Basic Settings Section
            this.showBasicSettings = EditorGUILayout.Foldout(this.showBasicSettings, "Basic Settings", true, EditorStyles.foldoutHeader);

            if (this.showBasicSettings)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(this.weightProp, new GUIContent("Weight"));
                EditorGUILayout.PropertyField(this.rotationOffsetProp, new GUIContent("Rotation Offset"));
                EditorGUILayout.PropertyField(this.constraintActiveProp, new GUIContent("Enable Constraint"));
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.Space(5);

            // Source Settings Section
            this.showSourcesSettings = EditorGUILayout.Foldout(this.showSourcesSettings, "Constraint Source Settings", true, EditorStyles.foldoutHeader);

            if (this.showSourcesSettings)
            {
                EditorGUI.indentLevel++;
                // Single Source Settings
                EditorGUILayout.PropertyField(this.sourceTransformProp, new GUIContent("Source Transform"));
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.Space(5);

            // Constraint Settings Section
            this.showConstraintSettings = EditorGUILayout.Foldout(this.showConstraintSettings, "Axis Constraint Settings", true, EditorStyles.foldoutHeader);

            if (this.showConstraintSettings)
            {
                EditorGUI.indentLevel++;

                // X Axis Constraint
                this.DrawAxisConstraint("X Axis", this.constraintAxesProp.FindPropertyRelative("x"),
                                        ref this.xMinAngle, ref this.xMaxAngle, this.xMinAngleProp, this.xMaxAngleProp);

                EditorGUILayout.Space(5);

                // Y Axis Constraint
                this.DrawAxisConstraint("Y Axis", this.constraintAxesProp.FindPropertyRelative("y"),
                                        ref this.yMinAngle, ref this.yMaxAngle, this.yMinAngleProp, this.yMaxAngleProp);

                EditorGUILayout.Space(5);

                // Z Axis Constraint
                this.DrawAxisConstraint("Z Axis", this.constraintAxesProp.FindPropertyRelative("z"),
                                        ref this.zMinAngle, ref this.zMaxAngle, this.zMinAngleProp, this.zMaxAngleProp);

                EditorGUI.indentLevel--;
            }

            // Apply changes
            this.serializedObject.ApplyModifiedProperties();

            // Continuous update (for debug info)
            if (Application.isPlaying && this.showDebugInfo)
            {
                this.Repaint();
            }
        }

        public void OnSceneGUI()
        {
            var constraint = (RotationLimitConstraint)this.target;

            if (!constraint.constraintActive || constraint.sourceTransform == null)
                return;

            // 色の設定
            var xColor = constraint.constraintAxes.x ? Color.red : Color.gray;
            var yColor = constraint.constraintAxes.y ? Color.green : Color.gray;
            var zColor = constraint.constraintAxes.z ? Color.blue : Color.gray;

            // 対象のTransformを取得
            var targetTransform = constraint.transform;
            var position = targetTransform.position;

            // DrawingScope で変換行列を設定
            using (new Handles.DrawingScope(Matrix4x4.TRS(position, constraint.initialRotation, Vector3.one)))
            {
                var radius = HandleUtility.GetHandleSize(position) * 1.0f;

                // X軸の制限を描画
                Handles.color = xColor;
                var xAxis = Vector3.right;
                var xPerpendicular = Vector3.up;
                Handles.DrawWireArc(Vector3.zero, xAxis, xPerpendicular, constraint.xMaxAngle, radius);
                Handles.DrawWireArc(Vector3.zero, xAxis, xPerpendicular, constraint.xMinAngle, radius);
                // 制限範囲を塗りつぶし表示
                if (constraint.constraintAxes.x)
                {
                    Handles.color = new Color(xColor.r, xColor.g, xColor.b, 0.2f);
                    Handles.DrawSolidArc(Vector3.zero, xAxis, Quaternion.AngleAxis(constraint.xMinAngle, xAxis) * xPerpendicular,
                                         constraint.xMaxAngle - constraint.xMinAngle, radius);
                }

                // Y軸の制限を描画
                Handles.color = yColor;
                var yAxis = Vector3.up;
                var yPerpendicular = Vector3.forward;
                Handles.DrawWireArc(Vector3.zero, yAxis, yPerpendicular, constraint.yMaxAngle, radius);
                Handles.DrawWireArc(Vector3.zero, yAxis, yPerpendicular, constraint.yMinAngle, radius);
                // 制限範囲を塗りつぶし表示
                if (constraint.constraintAxes.y)
                {
                    Handles.color = new Color(yColor.r, yColor.g, yColor.b, 0.2f);
                    Handles.DrawSolidArc(Vector3.zero, yAxis, Quaternion.AngleAxis(constraint.yMinAngle, yAxis) * yPerpendicular,
                                         constraint.yMaxAngle - constraint.yMinAngle, radius);
                }

                // Z軸の制限を描画
                Handles.color = zColor;
                var zAxis = Vector3.forward;
                var zPerpendicular = Vector3.up;
                Handles.DrawWireArc(Vector3.zero, zAxis, zPerpendicular, constraint.zMaxAngle, radius);
                Handles.DrawWireArc(Vector3.zero, zAxis, zPerpendicular, constraint.zMinAngle, radius);
                // 制限範囲を塗りつぶし表示
                if (constraint.constraintAxes.z)
                {
                    Handles.color = new Color(zColor.r, zColor.g, zColor.b, 0.2f);
                    Handles.DrawSolidArc(Vector3.zero, zAxis, Quaternion.AngleAxis(constraint.zMinAngle, zAxis) * zPerpendicular,
                                         constraint.zMaxAngle - constraint.zMinAngle, radius);
                }
            }
        }

        private void DrawAxisConstraint(string axisLabel, SerializedProperty enableProp,
                                        ref float minVal, ref float maxVal,
                                        SerializedProperty minProp, SerializedProperty maxProp)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            // Axis header and enable toggle
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(axisLabel, EditorStyles.boldLabel, GUILayout.Width(68));

            // Use color coding for enable/disable toggle
            var toggleStyle = new GUIStyle(EditorStyles.toggle);
            toggleStyle.normal.textColor = enableProp.boolValue ? Color.green : Color.gray;
            enableProp.boolValue = EditorGUILayout.Toggle(enableProp.boolValue, toggleStyle, GUILayout.Width(32));

            // Display current range above slider
            EditorGUILayout.LabelField($"Range: [{minVal:F0}° to {maxVal:F0}°]", EditorStyles.miniLabel);

            EditorGUILayout.EndHorizontal();

            GUI.enabled = enableProp.boolValue;

            // Min-Max Slider
            EditorGUILayout.BeginHorizontal();

            minVal = EditorGUILayout.FloatField(GUIContent.none, Mathf.Round(minVal), GUILayout.Width(54));
            EditorGUILayout.MinMaxSlider(
                ref minVal,
                ref maxVal,
                MIN_ANGLE,
                MAX_ANGLE
            );
            maxVal = EditorGUILayout.FloatField(GUIContent.none, Mathf.Round(maxVal), GUILayout.Width(54));
            EditorGUILayout.EndHorizontal();

            // Special preset buttons
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Fixed"))
            {
                minVal = 0;
                maxVal = 0;
            }
            if (GUILayout.Button("Free Rotation"))
            {
                minVal = MIN_ANGLE;
                maxVal = MAX_ANGLE;
            }
            if (GUILayout.Button("Half Rotation"))
            {
                minVal = -90;
                maxVal = 90;
            }
            EditorGUILayout.EndHorizontal();

            // Update serialized property values
            minProp.floatValue = minVal;
            maxProp.floatValue = maxVal;

            GUI.enabled = true;
            EditorGUILayout.EndVertical();
        }

        // Custom preview (between scene view and game view)
        public override bool HasPreviewGUI() => true;

        public override void OnPreviewGUI(Rect r, GUIStyle background)
        {
            // Visual representation of the constraint
            var constraint = (RotationLimitConstraint)this.target;

            if (constraint == null || Event.current.type != EventType.Repaint)
                return;

            // Preview area setup
            var center = new Vector2(r.width / 2, r.height / 2);
            var radius = Mathf.Min(r.width, r.height) * 0.4f;

            // Background
            EditorGUI.DrawRect(r, new Color(0.2f, 0.2f, 0.2f, 1));

            // Draw X, Y, Z axes
            var constraintAxes = constraint.constraintAxes;
            this.DrawAxis(r, center, radius, Vector3.right, Color.red, "X", constraintAxes.x);
            this.DrawAxis(r, center, radius, Vector3.up, Color.green, "Y", constraintAxes.y);
            this.DrawAxis(r, center, radius, Vector3.forward, Color.blue, "Z", constraintAxes.z);

            // Display constraint ranges
            if (constraintAxes.x) this.DrawAngleArc(r, center, radius * 0.6f, Vector3.right, this.xMinAngle, this.xMaxAngle, new Color(1, 0, 0, 0.3f));

            if (constraintAxes.y) this.DrawAngleArc(r, center, radius * 0.7f, Vector3.up, this.yMinAngle, this.yMaxAngle, new Color(0, 1, 0, 0.3f));

            if (constraintAxes.z) this.DrawAngleArc(r, center, radius * 0.8f, Vector3.forward, this.zMinAngle, this.zMaxAngle, new Color(0, 0, 1, 0.3f));

            // Explanation about logarithmic mapping
            GUI.Label(new Rect(10, r.height - 60, r.width - 20, 50),
                     "Because logarithmic mapping is used, the displayed angles differ from conventional Euler angles.\n" +
                     "This representation avoids gimbal lock and provides more natural movement.",
                     EditorStyles.wordWrappedMiniLabel);
        }

        // Draw axis
        private void DrawAxis(Rect r, Vector2 center, float radius, Vector3 direction, Color color, string label, bool isConstrained)
        {
            Handles.color = isConstrained ? color : Color.gray;
            var start = center;
            var end = center + new Vector2(direction.x, -direction.y) * radius;

            Handles.DrawLine(start, end);
            Handles.Label(end, label);
        }

        // Draw angle arc
        private void DrawAngleArc(Rect r, Vector2 center, float radius, Vector3 axis, float minAngle, float maxAngle, Color color)
        {
            Handles.color = color;
            // Draw arc (simplified for 2D representation)
            Handles.DrawSolidArc(
                center,
                new Vector3(0, 0, 1),
                new Vector3(1, 0, 0),
                maxAngle - minAngle,
                radius);
        }

        // Custom toolbar for visual feedback
        public override void OnPreviewSettings()
        {
            GUILayout.Label("Logarithmic Mapping Rotation Constraint Preview", EditorStyles.boldLabel);
        }
    }
}
