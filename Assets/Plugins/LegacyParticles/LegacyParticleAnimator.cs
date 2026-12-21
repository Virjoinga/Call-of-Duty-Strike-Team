using UnityEngine;

// Stand-in for UnityEngine.ParticleAnimator (see LegacyParticleEmitter). The emitter reads force, rndForce,
// damping, sizeGrow and the rotation axes every frame; a change to the colours needs Invalidate, which the
// properties below call.
[DisallowMultipleComponent]
[AddComponentMenu("Effects/Legacy Particles/Legacy Particle Animator")]
public class LegacyParticleAnimator : MonoBehaviour
{
	[SerializeField]
	private bool m_DoesAnimateColor = true;

	[SerializeField]
	private Color[] m_ColorAnimation = new Color[5]
	{
		Color.white,
		Color.white,
		Color.white,
		Color.white,
		Color.white
	};

	public Vector3 worldRotationAxis;

	public Vector3 localRotationAxis;

	public float sizeGrow;

	public Vector3 rndForce;

	public Vector3 force;

	public float damping = 1f;

	public bool autodestruct;

	private LegacyParticleEmitter m_Emitter;

	public bool doesAnimateColor
	{
		get
		{
			return m_DoesAnimateColor;
		}
		set
		{
			m_DoesAnimateColor = value;
			Invalidate();
		}
	}

	// Like the legacy property this hands out a copy: assign the array back to change the colours.
	public Color[] colorAnimation
	{
		get
		{
			Color[] result = new Color[5];
			for (int i = 0; i < 5; i++)
			{
				result[i] = (m_ColorAnimation != null && i < m_ColorAnimation.Length) ? m_ColorAnimation[i] : Color.white;
			}
			return result;
		}
		set
		{
			if (m_ColorAnimation == null || m_ColorAnimation.Length != 5)
			{
				m_ColorAnimation = new Color[5];
			}
			for (int i = 0; i < 5; i++)
			{
				m_ColorAnimation[i] = (value != null && i < value.Length) ? value[i] : Color.white;
			}
			Invalidate();
		}
	}

	// The five colours spread evenly over the particle's life, as the legacy animator blended them.
	public Gradient BuildGradient()
	{
		GradientColorKey[] colours = new GradientColorKey[5];
		GradientAlphaKey[] alphas = new GradientAlphaKey[5];
		for (int i = 0; i < 5; i++)
		{
			Color c = (m_ColorAnimation != null && i < m_ColorAnimation.Length) ? m_ColorAnimation[i] : Color.white;
			float time = (float)i / 4f;
			colours[i] = new GradientColorKey(c, time);
			alphas[i] = new GradientAlphaKey(c.a, time);
		}
		Gradient gradient = new Gradient();
		gradient.SetKeys(colours, alphas);
		return gradient;
	}

	private void Invalidate()
	{
		if (m_Emitter == null)
		{
			m_Emitter = GetComponent<LegacyParticleEmitter>();
		}
		if (m_Emitter != null)
		{
			m_Emitter.Invalidate();
		}
	}

	private void OnEnable()
	{
		Invalidate();
	}

	private void OnDisable()
	{
		Invalidate();
	}
}
