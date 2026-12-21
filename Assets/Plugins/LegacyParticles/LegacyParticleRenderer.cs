using UnityEngine;

// Stand-in for UnityEngine.ParticleRenderer (see LegacyParticleEmitter). It holds the settings; the emitter
// copies them to the ParticleSystemRenderer it owns.
[DisallowMultipleComponent]
[AddComponentMenu("Effects/Legacy Particles/Legacy Particle Renderer")]
public class LegacyParticleRenderer : MonoBehaviour
{
	[SerializeField]
	private Material m_Material;

	[SerializeField]
	private LegacyParticleRenderMode m_ParticleRenderMode;

	[SerializeField]
	private float m_LengthScale = 2f;

	[SerializeField]
	private float m_VelocityScale;

	[SerializeField]
	private float m_CameraVelocityScale;

	[SerializeField]
	private float m_MaxParticleSize = 0.25f;

	[SerializeField]
	private int m_UVAnimationXTile = 1;

	[SerializeField]
	private int m_UVAnimationYTile = 1;

	[SerializeField]
	private float m_UVAnimationCycles = 1f;

	private LegacyParticleEmitter m_Emitter;

	private Material m_OwnMaterial;

	public Material sharedMaterial
	{
		get
		{
			return m_Material;
		}
		set
		{
			m_Material = value;
			Invalidate();
		}
	}

	// As with Renderer.material, reading it gives this renderer its own copy.
	public Material material
	{
		get
		{
			if (m_Material != null && m_Material != m_OwnMaterial)
			{
				m_OwnMaterial = new Material(m_Material);
				m_Material = m_OwnMaterial;
				Invalidate();
			}
			return m_Material;
		}
		set
		{
			m_Material = value;
			Invalidate();
		}
	}

	public LegacyParticleRenderMode particleRenderMode
	{
		get
		{
			return m_ParticleRenderMode;
		}
		set
		{
			m_ParticleRenderMode = value;
			Invalidate();
		}
	}

	public float lengthScale
	{
		get
		{
			return m_LengthScale;
		}
		set
		{
			m_LengthScale = value;
			Invalidate();
		}
	}

	public float velocityScale
	{
		get
		{
			return m_VelocityScale;
		}
		set
		{
			m_VelocityScale = value;
			Invalidate();
		}
	}

	public float cameraVelocityScale
	{
		get
		{
			return m_CameraVelocityScale;
		}
		set
		{
			m_CameraVelocityScale = value;
			Invalidate();
		}
	}

	public float maxParticleSize
	{
		get
		{
			return m_MaxParticleSize;
		}
		set
		{
			m_MaxParticleSize = value;
			Invalidate();
		}
	}

	public int uvAnimationXTile
	{
		get
		{
			return m_UVAnimationXTile;
		}
		set
		{
			m_UVAnimationXTile = value;
			Invalidate();
		}
	}

	public int uvAnimationYTile
	{
		get
		{
			return m_UVAnimationYTile;
		}
		set
		{
			m_UVAnimationYTile = value;
			Invalidate();
		}
	}

	public float uvAnimationCycles
	{
		get
		{
			return m_UVAnimationCycles;
		}
		set
		{
			m_UVAnimationCycles = value;
			Invalidate();
		}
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

	private void OnDestroy()
	{
		if (m_OwnMaterial != null)
		{
			Object.Destroy(m_OwnMaterial);
		}
	}
}
