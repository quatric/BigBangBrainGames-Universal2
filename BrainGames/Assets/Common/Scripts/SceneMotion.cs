using UnityEngine;

namespace BigBangBrain
{
	// The few scenery scripts of the original that move things: ConstantRotation, RandomRotationAtStart, Jitter.
	public class SceneMotion : MonoBehaviour
	{
		public Vector3 spin;            // degrees per second, local axes
		public int randomAxis; public float randomAmount;
		public float jitterSpeed; public Vector3 jitterRange;
		Vector3 basePos; float seed;

		void Start()
		{
			basePos = transform.localPosition; seed = Random.value * 100f;
			if (randomAmount > 0f)
			{
				var e = transform.localEulerAngles;
				float r = Random.value * 360f * randomAmount;
				if (randomAxis == 0) e.x = r; else if (randomAxis == 1) e.y = r; else e.z = r;
				transform.localEulerAngles = e;
			}
		}

		void Update()
		{
			if (spin != Vector3.zero) transform.Rotate(spin * Time.deltaTime, Space.Self);
			if (jitterSpeed > 0f)
			{
				float t = Time.time * jitterSpeed * 10f + seed;
				transform.localPosition = basePos + new Vector3((Mathf.PerlinNoise(t, 0.1f) - 0.5f) * jitterRange.x, (Mathf.PerlinNoise(0.2f, t) - 0.5f) * jitterRange.y, (Mathf.PerlinNoise(t, t) - 0.5f) * jitterRange.z) * 2f;
			}
		}
	}
}
