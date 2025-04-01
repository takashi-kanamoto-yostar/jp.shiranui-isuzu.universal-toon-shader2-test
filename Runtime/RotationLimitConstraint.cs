using UnityEngine;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Burst;

namespace KinematicSolver
{
    /// <summary>
    /// Rotation constraint component that uses quaternion logarithmic mapping with JobSystem
    /// for high performance and gimbal lock avoidance.
    /// Works in both Play mode and Edit mode with single constraint source.
    /// </summary>
    [ExecuteAlways]
    internal sealed class RotationLimitConstraint : MonoBehaviour
    {
        [Tooltip("Transform that acts as the source of the constraint")]
        public Transform sourceTransform;

        [Tooltip("Overall weight of the constraint")]
        [Range(0f, 1f)]
        public float weight = 1f;

        [Tooltip("Specify which axes to enable for constraint")]
        public Vector3Bool constraintAxes = new(true, true, true);

        [Tooltip("Rotation offset (degrees)")]
        public Vector3 rotationOffset = Vector3.zero;

        [Tooltip("Timing for constraint application")]
        public bool constraintActive = true;

        [Tooltip("Minimum angle around X axis (degrees)")]
        public float xMinAngle = -60f;

        [Tooltip("Maximum angle around X axis (degrees)")]
        public float xMaxAngle = 60f;

        [Tooltip("Minimum angle around Y axis (degrees)")]
        public float yMinAngle = -60f;

        [Tooltip("Maximum angle around Y axis (degrees)")]
        public float yMaxAngle = 60f;

        [Tooltip("Minimum angle around Z axis (degrees)")]
        public float zMinAngle = -45f;

        [Tooltip("Maximum angle around Z axis (degrees)")]
        public float zMaxAngle = 45f;

        // Reference quaternion for the initial state
        internal Quaternion initialRotation;
        private bool initialized;

        // JobSystem variables
        private JobHandle jobHandle;
        private NativeArray<quaternion> sourceRotation;
        private NativeArray<quaternion> resultRotation;
        private NativeArray<float3> debugLogRotation;
        private bool nativeArraysInitialized;

        [System.Serializable]
        public struct Vector3Bool
        {
            public bool x;
            public bool y;
            public bool z;

            public Vector3Bool(bool x, bool y, bool z)
            {
                this.x = x;
                this.y = y;
                this.z = z;
            }
        }

        /// <summary>
        /// Burst-compiled job for both calculating and applying the constraint
        /// </summary>
        [BurstCompile]
        private struct RotationConstraintJob : IJob
        {
            // Input
            [ReadOnly] public NativeArray<quaternion> SourceRotation;
            [ReadOnly] public quaternion InitialRotation;
            [ReadOnly] public quaternion OriginalRotation;
            [ReadOnly] public float3 RotationOffsetRad;
            [ReadOnly] public bool3 ConstraintAxes;
            [ReadOnly] public float3 MinAnglesRad;
            [ReadOnly] public float3 MaxAnglesRad;
            [ReadOnly] public float Weight;

            // Output
            public NativeArray<quaternion> ResultRotation;
            public NativeArray<float3> DebugLogRotation;

            public void Execute()
            {
                // Get source rotation in local space
                var localSourceRotation = math.mul(math.inverse(this.InitialRotation), this.SourceRotation[0]);

                // Convert to log space - this represents the rotation as a 3D vector
                var logSource = QuaternionToLogVector(localSourceRotation);

                // Apply rotation offset in log space
                var offsetLogRotation = logSource + this.RotationOffsetRad;

                // Store original (unweighted by global weight) log rotation for debugging
                this.DebugLogRotation[0] = offsetLogRotation;

                // Phase 1: Apply global weight to scale the rotation effect
                // This controls HOW MUCH the target rotation affects the object overall
                var weightedLogRotation = offsetLogRotation * this.Weight;

                // Convert to quaternion
                var targetLocalRotation = LogVectorToQuaternion(weightedLogRotation);

                // Apply the weighted local rotation to world space
                var targetWorldRotation = math.mul(this.InitialRotation, targetLocalRotation);

                // Phase 2: Apply constraints to the rotation
                // Convert back to local space for constraint application
                var targetLocalConstrainedRotation = math.mul(math.inverse(this.InitialRotation), targetWorldRotation);

                // Convert to log space for constraint application
                var targetLocalLogVector = QuaternionToLogVector(targetLocalConstrainedRotation);

                // Apply constraints to each axis
                var x = this.LimitRotationAngles(this.ConstraintAxes.x, targetLocalLogVector.x, this.MinAnglesRad.x, this.MaxAnglesRad.x);
                var y = this.LimitRotationAngles(this.ConstraintAxes.y, targetLocalLogVector.y, this.MinAnglesRad.y, this.MaxAnglesRad.y);
                var z = this.LimitRotationAngles(this.ConstraintAxes.z, targetLocalLogVector.z, this.MinAnglesRad.z, this.MaxAnglesRad.z);
                var constrainedLogVector = new float3(x, y, z);

                // Convert back to quaternion
                var constrainedLocalRotation = LogVectorToQuaternion(constrainedLogVector);

                // Convert to world space for final result
                var constrainedRotation = math.mul(this.InitialRotation, constrainedLocalRotation);

                // Set the result
                this.ResultRotation[0] = constrainedRotation;
            }

            private float LimitRotationAngles(bool b, float v, float min, float max) => b ? math.clamp(v, min, max) : math.clamp(v, -180, 180);

            /// <summary>
            /// Converts a quaternion to a 3D vector in logarithmic space
            /// </summary>
            private static float3 QuaternionToLogVector(quaternion q)
            {
                // Ensure the quaternion is normalized
                q = math.normalize(q);

                // Extract the vector part (imaginary components)
                var v = new float3(q.value.x, q.value.y, q.value.z);
                var s = q.value.w;  // Real component

                // Handle the special case of identity rotation
                var vLength = math.length(v);
                if (vLength < 1e-8f)
                    return float3.zero;

                // Calculate the angle and axis
                var angle = 2f * math.atan2(vLength, s);
                var axis = v / vLength;

                // Scale the axis by the angle to get the log-vector
                return axis * angle;
            }

            /// <summary>
            /// Converts a 3D vector in logarithmic space back to a quaternion
            /// </summary>
            private static quaternion LogVectorToQuaternion(float3 logVector)
            {
                // Calculate the magnitude of the log vector
                var magnitude = math.length(logVector);

                // If the magnitude is very small, return identity quaternion
                if (magnitude < 1e-8f)
                    return quaternion.identity;

                // Calculate the axis and angle
                var axis = logVector / magnitude;
                var angle = magnitude;

                // Create the quaternion using half-angle formula
                var halfAngle = angle * 0.5f;
                var sinHalfAngle = math.sin(halfAngle);

                return new quaternion(
                    axis.x * sinHalfAngle,
                    axis.y * sinHalfAngle,
                    axis.z * sinHalfAngle,
                    math.cos(halfAngle)
                );
            }
        }

        private void Awake()
        {
            this.InitializeIfNeeded();
        }

        private void OnEnable()
        {
            this.InitializeIfNeeded();
        }

        private void OnDisable()
        {
            this.DisposeNativeArrays();
        }

        private void OnDestroy()
        {
            this.DisposeNativeArrays();
        }

        private void InitializeIfNeeded()
        {
            if (this.initialized) return;
            this.initialRotation = this.transform.localRotation;
            this.initialized = true;
        }

        /// <summary>
        /// Initialize native arrays for JobSystem
        /// </summary>
        private void InitializeNativeArrays()
        {
            if (this.nativeArraysInitialized) return;
            this.resultRotation = new NativeArray<quaternion>(1, Allocator.Persistent);
            this.sourceRotation = new NativeArray<quaternion>(1, Allocator.Persistent);
            this.debugLogRotation = new NativeArray<float3>(1, Allocator.Persistent);
            this.nativeArraysInitialized = true;
        }

        /// <summary>
        /// Dispose native arrays
        /// </summary>
        private void DisposeNativeArrays()
        {
            if (!this.nativeArraysInitialized) return;
            // Complete any scheduled jobs
            if (!this.jobHandle.IsCompleted) this.jobHandle.Complete();

            // Dispose of native containers
            if (this.resultRotation.IsCreated) this.resultRotation.Dispose();

            if (this.sourceRotation.IsCreated) this.sourceRotation.Dispose();

            if (this.debugLogRotation.IsCreated) this.debugLogRotation.Dispose();

            this.nativeArraysInitialized = false;
        }

        private void LateUpdate()
        {
            if (!this.constraintActive || this.sourceTransform == null)
                return;

            this.ApplyRotationConstraint();
        }

        /// <summary>
        /// Applies rotation constraint using JobSystem for both Play and Edit modes
        /// </summary>
        private void ApplyRotationConstraint()
        {
            // Store original rotation
            var originalRotation = this.transform.localRotation;

            // Initialize native arrays
            this.InitializeNativeArrays();

            // Populate source data
            this.sourceRotation[0] = this.sourceTransform ? this.sourceTransform.rotation : Quaternion.identity;

            // Schedule the job
            var job = new RotationConstraintJob
            {
                SourceRotation = this.sourceRotation,
                InitialRotation = this.initialRotation,
                OriginalRotation = originalRotation,
                RotationOffsetRad = new float3(this.rotationOffset.x * Mathf.Deg2Rad, this.rotationOffset.y * Mathf.Deg2Rad, this.rotationOffset.z * Mathf.Deg2Rad),
                ConstraintAxes = new bool3(this.constraintAxes.x, this.constraintAxes.y, this.constraintAxes.z),
                MinAnglesRad = new float3(this.xMinAngle * Mathf.Deg2Rad, this.yMinAngle * Mathf.Deg2Rad, this.zMinAngle * Mathf.Deg2Rad),
                MaxAnglesRad = new float3(this.xMaxAngle * Mathf.Deg2Rad, this.yMaxAngle * Mathf.Deg2Rad, this.zMaxAngle * Mathf.Deg2Rad),
                Weight = this.weight,
                ResultRotation = this.resultRotation,
                DebugLogRotation = this.debugLogRotation
            };

            // Schedule and complete immediately
            this.jobHandle = job.Schedule();
            this.jobHandle.Complete();

            // Update the transform with the result
            this.transform.localRotation = this.resultRotation[0];
        }

        /// <summary>
        /// Reset the object to its initial orientation
        /// </summary>
        public void ResetOrientation()
        {
            this.transform.localRotation = this.initialRotation;
        }
    }
}
