using UnityEngine;

// Unity 2018.2 removed the scripting API of the legacy particle system (ParticleEmitter, ParticleAnimator,
// ParticleRenderer): the components still exist and still play what is serialized in them, but a script can no
// longer switch them on or off, emit from them or change them.
//
// This component, with LegacyParticleAnimator and LegacyParticleRenderer, offers that old API on top of a
// ParticleSystem it creates at runtime. It is meant for effects a script has to drive (the weapon shell casings).
// Emission and the animator's forces follow the legacy rules; the ParticleSystem only stores, ages and draws the
// particles. Legacy emitters that just play by themselves are left as they are.
[DisallowMultipleComponent]
[AddComponentMenu("Effects/Legacy Particles/Legacy Particle Emitter")]
public class LegacyParticleEmitter : MonoBehaviour
{
	// Field names follow UnityEngine.ParticleEmitter / EllipsoidParticleEmitter.
	public bool emit = true;

	public float minSize = 0.1f;

	public float maxSize = 0.1f;

	public float minEnergy = 3f;

	public float maxEnergy = 3f;

	public float minEmission = 50f;

	public float maxEmission = 50f;

	public Vector3 worldVelocity;

	public Vector3 localVelocity;

	public Vector3 rndVelocity;

	public float emitterVelocityScale = 0.05f;

	public Vector3 tangentVelocity;

	public float angularVelocity;

	public float rndAngularVelocity;

	public bool rndRotation;

	public bool useWorldSpace = true;

	public bool oneShot;

	public Vector3 ellipsoid = Vector3.one;

	public float minEmitterRange;

	private const int MaxParticles = 4096;

	private static ParticleSystem.Particle[] s_Buffer = new ParticleSystem.Particle[64];

	private ParticleSystem m_System;

	private ParticleSystemRenderer m_SystemRenderer;

	private LegacyParticleAnimator m_Animator;

	private LegacyParticleRenderer m_Renderer;

	private bool m_Dirty = true;

	private bool m_AppliedWorldSpace;

	private bool m_HasLastPosition;

	private Vector3 m_LastPosition;

	private float m_EmissionRemainder;

	private bool m_HadParticles;

	public int particleCount
	{
		get
		{
			return (m_System != null) ? m_System.particleCount : 0;
		}
	}

	// The animator and the renderer call this when one of their settings changes.
	public void Invalidate()
	{
		m_Dirty = true;
	}

	// Emits like the automatic emission does: a random count between minEmission and maxEmission.
	public void Emit()
	{
		Emit(Mathf.RoundToInt(Random.Range(minEmission, maxEmission)));
	}

	public void Emit(int count)
	{
		// A scripted emission does not add the emitter's own movement (the legacy emitter reset its position first).
		EmitDefault(count, Vector3.zero);
	}

	// Position and velocity are in the simulation space: world if useWorldSpace, else local.
	public void Emit(Vector3 pos, Vector3 velocity, float size, float energy, Color color)
	{
		Emit(pos, velocity, size, energy, color, 0f, 0f);
	}

	public void Emit(Vector3 pos, Vector3 velocity, float size, float energy, Color color, float rotation, float angularVelocity)
	{
		Prepare();
		ParticleSystem.EmitParams emitParams = default(ParticleSystem.EmitParams);
		emitParams.position = pos;
		emitParams.velocity = velocity;
		emitParams.startSize = size;
		emitParams.startLifetime = energy;
		emitParams.startColor = color;
		emitParams.rotation = rotation;
		emitParams.angularVelocity = angularVelocity;
		m_System.Emit(emitParams, 1);
		m_HadParticles = true;
	}

	public void ClearParticles()
	{
		if (m_System != null)
		{
			m_System.Clear(false);
		}
	}

	public void Simulate(float deltaTime)
	{
		Prepare();
		m_System.Simulate(deltaTime, false, false);
		m_System.Play(false);
	}

	private void Awake()
	{
		EnsureSystem();
	}

	private void OnEnable()
	{
		m_Dirty = true;
		m_HasLastPosition = false;
		if (m_System != null && !m_System.isPlaying)
		{
			m_System.Play(false);
		}
	}

	private void LateUpdate()
	{
		Prepare();
		float deltaTime = Time.deltaTime;
		Vector3 position = base.transform.position;
		Vector3 emitterVelocity = Vector3.zero;
		if (m_HasLastPosition && deltaTime > 0f)
		{
			emitterVelocity = (position - m_LastPosition) / deltaTime;
		}
		m_LastPosition = position;
		m_HasLastPosition = true;
		int alive = m_System.particleCount;
		if (m_Animator != null)
		{
			if (alive > 0)
			{
				Animate(deltaTime, alive);
			}
			else if (m_HadParticles && m_Animator.autodestruct)
			{
				Object.Destroy(base.gameObject);
				return;
			}
		}
		if (!emit)
		{
			return;
		}
		if (oneShot)
		{
			// A one-shot emitter sends everything at once, and again once all of it has died.
			if (alive == 0)
			{
				EmitDefault(Mathf.RoundToInt(Random.Range(minEmission, maxEmission)), emitterVelocity);
			}
			return;
		}
		m_EmissionRemainder += Random.Range(minEmission, maxEmission) * deltaTime;
		int count = (int)m_EmissionRemainder;
		if (count > 0)
		{
			m_EmissionRemainder -= count;
			EmitDefault(count, emitterVelocity);
		}
	}

	private void EmitDefault(int count, Vector3 emitterVelocity)
	{
		if (count <= 0)
		{
			return;
		}
		Prepare();
		Transform t = base.transform;
		Vector3 position = t.position;
		Quaternion rotation = t.rotation;
		Vector3 baseVelocity = worldVelocity + rotation * localVelocity + emitterVelocity * emitterVelocityScale;
		bool hasEllipsoid = ellipsoid != Vector3.zero;
		bool hasRndVelocity = rndVelocity != Vector3.zero;
		bool hasTangent = tangentVelocity != Vector3.zero;
		float frameTime = Time.deltaTime;
		ParticleSystem.EmitParams emitParams = default(ParticleSystem.EmitParams);
		emitParams.startColor = Color.white;
		for (int i = 0; i < count; i++)
		{
			Vector3 offset = Vector3.zero;
			if (hasEllipsoid)
			{
				offset = rotation * RandomPointInEllipsoid();
			}
			Vector3 velocity = baseVelocity;
			if (hasRndVelocity)
			{
				velocity += rotation * Vector3.Scale(Random.insideUnitSphere, rndVelocity);
			}
			if (hasTangent && offset != Vector3.zero)
			{
				Vector3 normal = offset.normalized;
				Vector3 right = Vector3.Cross(rotation * Vector3.up, normal).normalized;
				Vector3 forward = Vector3.Cross(right, normal);
				velocity += -right * tangentVelocity.x - forward * tangentVelocity.y + normal * tangentVelocity.z;
			}
			// The legacy emitter spread new particles over the frame: each starts a random part of a frame along its way.
			Vector3 worldPosition = position + offset + velocity * (Random.value * frameTime);
			if (useWorldSpace)
			{
				emitParams.position = worldPosition;
				emitParams.velocity = velocity;
			}
			else
			{
				emitParams.position = t.InverseTransformPoint(worldPosition);
				emitParams.velocity = t.InverseTransformDirection(velocity);
			}
			emitParams.startSize = Random.Range(minSize, maxSize);
			emitParams.startLifetime = Random.Range(minEnergy, maxEnergy);
			emitParams.rotation = rndRotation ? Random.Range(0f, 360f) : 0f;
			float spin = angularVelocity;
			if (rndAngularVelocity > 0f)
			{
				spin += Random.Range(-rndAngularVelocity, rndAngularVelocity);
			}
			emitParams.angularVelocity = spin;
			m_System.Emit(emitParams, 1);
		}
		m_HadParticles = true;
	}

	private Vector3 RandomPointInEllipsoid()
	{
		Vector3 point = Random.insideUnitSphere;
		if (minEmitterRange > 0f)
		{
			float length = point.magnitude;
			if (length > 1E-05f)
			{
				point *= Mathf.Lerp(Mathf.Clamp01(minEmitterRange), 1f, length) / length;
			}
		}
		return Vector3.Scale(point, ellipsoid);
	}

	// What ParticleAnimator did every frame: force, random force, damping, growth and rotation about an axis.
	private void Animate(float deltaTime, int alive)
	{
		Vector3 force = m_Animator.force;
		Vector3 rndForce = m_Animator.rndForce;
		float damping = m_Animator.damping;
		float sizeGrow = m_Animator.sizeGrow;
		Vector3 axis = m_Animator.worldRotationAxis + base.transform.rotation * m_Animator.localRotationAxis;
		bool hasForce = force != Vector3.zero;
		bool hasRndForce = rndForce != Vector3.zero;
		bool hasDamping = damping != 1f;
		bool hasGrow = sizeGrow != 0f;
		bool hasAxis = axis != Vector3.zero;
		if (!hasForce && !hasRndForce && !hasDamping && !hasGrow && !hasAxis)
		{
			return;
		}
		if (s_Buffer.Length < alive)
		{
			s_Buffer = new ParticleSystem.Particle[Mathf.NextPowerOfTwo(alive)];
		}
		int count = m_System.GetParticles(s_Buffer);
		Vector3 centre = base.transform.position;
		if (!useWorldSpace)
		{
			Transform t = base.transform;
			force = t.InverseTransformDirection(force);
			axis = t.InverseTransformDirection(axis);
			centre = Vector3.zero;
		}
		Vector3 forceStep = force * deltaTime;
		float dampingStep = hasDamping ? Mathf.Pow(Mathf.Max(damping, 0f), deltaTime) : 1f;
		float growStep = 1f + sizeGrow * deltaTime;
		for (int i = 0; i < count; i++)
		{
			// Same order as the legacy animator (measured against 2017.4): damp, then add the forces,
			// and move with the new velocity. The particle system has already moved the particle with
			// the old velocity this frame, so only the difference is added here.
			Vector3 oldVelocity = s_Buffer[i].velocity;
			Vector3 velocity = oldVelocity;
			if (hasDamping)
			{
				velocity *= dampingStep;
			}
			if (hasForce)
			{
				velocity += forceStep;
			}
			if (hasRndForce)
			{
				velocity.x += Random.Range(-rndForce.x, rndForce.x) * deltaTime;
				velocity.y += Random.Range(-rndForce.y, rndForce.y) * deltaTime;
				velocity.z += Random.Range(-rndForce.z, rndForce.z) * deltaTime;
			}
			s_Buffer[i].velocity = velocity;
			s_Buffer[i].position += (velocity - oldVelocity) * deltaTime;
			if (hasAxis)
			{
				s_Buffer[i].position += Vector3.Cross(axis, s_Buffer[i].position - centre) * deltaTime;
			}
			if (hasGrow)
			{
				s_Buffer[i].startSize = Mathf.Max(0f, s_Buffer[i].startSize * growStep);
			}
		}
		m_System.SetParticles(s_Buffer, count);
	}

	private void Prepare()
	{
		EnsureSystem();
		if (m_Dirty || m_AppliedWorldSpace != useWorldSpace)
		{
			Apply();
		}
	}

	private void EnsureSystem()
	{
		if (m_System != null)
		{
			return;
		}
		m_System = GetComponent<ParticleSystem>();
		if (m_System == null)
		{
			m_System = base.gameObject.AddComponent<ParticleSystem>();
		}
		m_SystemRenderer = GetComponent<ParticleSystemRenderer>();
		// The system never emits by itself: every particle comes from EmitDefault or Emit.
		ParticleSystem.EmissionModule emission = m_System.emission;
		emission.enabled = false;
		ParticleSystem.ShapeModule shape = m_System.shape;
		shape.enabled = false;
		ParticleSystem.MainModule main = m_System.main;
		main.loop = true;
		main.playOnAwake = false;
		main.startSpeed = 0f;
		main.gravityModifier = 0f;
		main.maxParticles = MaxParticles;
		main.scalingMode = ParticleSystemScalingMode.Shape;
		main.simulationSpace = useWorldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
		m_AppliedWorldSpace = useWorldSpace;
		if (m_SystemRenderer != null)
		{
			m_SystemRenderer.enabled = false;
		}
		m_System.Play(false);
		m_Dirty = true;
	}

	private void Apply()
	{
		m_Dirty = false;
		m_Animator = GetComponent<LegacyParticleAnimator>();
		if (m_Animator != null && !m_Animator.enabled)
		{
			m_Animator = null;
		}
		m_Renderer = GetComponent<LegacyParticleRenderer>();
		if (m_AppliedWorldSpace != useWorldSpace)
		{
			ParticleSystem.MainModule main = m_System.main;
			main.simulationSpace = useWorldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
			m_AppliedWorldSpace = useWorldSpace;
		}
		ParticleSystem.ColorOverLifetimeModule colour = m_System.colorOverLifetime;
		if (m_Animator != null && m_Animator.doesAnimateColor)
		{
			colour.color = new ParticleSystem.MinMaxGradient(m_Animator.BuildGradient());
			colour.enabled = true;
		}
		else
		{
			colour.enabled = false;
		}
		if (m_SystemRenderer == null)
		{
			m_SystemRenderer = GetComponent<ParticleSystemRenderer>();
		}
		if (m_SystemRenderer == null)
		{
			return;
		}
		ParticleSystem.TextureSheetAnimationModule sheet = m_System.textureSheetAnimation;
		if (m_Renderer == null || !m_Renderer.enabled)
		{
			m_SystemRenderer.enabled = false;
			sheet.enabled = false;
			return;
		}
		m_SystemRenderer.enabled = true;
		m_SystemRenderer.sharedMaterial = m_Renderer.sharedMaterial;
		m_SystemRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		m_SystemRenderer.receiveShadows = false;
		m_SystemRenderer.minParticleSize = 0f;
		m_SystemRenderer.maxParticleSize = m_Renderer.maxParticleSize;
		m_SystemRenderer.sortMode = ParticleSystemSortMode.None;
		switch (m_Renderer.particleRenderMode)
		{
		case LegacyParticleRenderMode.Stretch:
			m_SystemRenderer.renderMode = ParticleSystemRenderMode.Stretch;
			m_SystemRenderer.lengthScale = m_Renderer.lengthScale;
			m_SystemRenderer.velocityScale = m_Renderer.velocityScale;
			m_SystemRenderer.cameraVelocityScale = m_Renderer.cameraVelocityScale;
			break;
		case LegacyParticleRenderMode.SortedBillboard:
			m_SystemRenderer.renderMode = ParticleSystemRenderMode.Billboard;
			m_SystemRenderer.sortMode = ParticleSystemSortMode.Distance;
			break;
		case LegacyParticleRenderMode.HorizontalBillboard:
			m_SystemRenderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
			break;
		case LegacyParticleRenderMode.VerticalBillboard:
			m_SystemRenderer.renderMode = ParticleSystemRenderMode.VerticalBillboard;
			break;
		default:
			m_SystemRenderer.renderMode = ParticleSystemRenderMode.Billboard;
			break;
		}
		int tilesX = Mathf.Max(1, m_Renderer.uvAnimationXTile);
		int tilesY = Mathf.Max(1, m_Renderer.uvAnimationYTile);
		if (tilesX > 1 || tilesY > 1)
		{
			sheet.enabled = true;
			sheet.numTilesX = tilesX;
			sheet.numTilesY = tilesY;
			sheet.animation = ParticleSystemAnimationType.WholeSheet;
			sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
			sheet.cycleCount = Mathf.Max(1, Mathf.RoundToInt(m_Renderer.uvAnimationCycles));
		}
		else
		{
			sheet.enabled = false;
		}
	}
}
