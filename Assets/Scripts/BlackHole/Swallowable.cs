using System;
using System.Collections.Generic;
using Demo2.City;
using UnityEngine;

namespace Demo2.BlackHole
{
    public enum SwallowCategory
    {
        Debris,
        StreetProp,
        Vegetation,
        Vehicle,
        Person,
        House,
        Commercial,
        Residential,
        Landmark
    }

    public sealed class Swallowable : MonoBehaviour
    {
        private const int MeshRadiusBands = 10;
        private const float MaxEatingAngularVelocity = 10f;

        [SerializeField] private float requiredRadius = 0.5f;
        [SerializeField] private int experienceReward = 1;
        [SerializeField] private float massValue = 1f;
        [SerializeField] private SwallowCategory category;

        private readonly List<Collider> bodyColliders = new List<Collider>();
        private IReadOnlyList<Collider> groundColliders = Array.Empty<Collider>();
        private HoleActor engagedActor;
        private BlackHoleGameManager game;
        private Rigidbody body;
        private bool consumed;
        private bool engaged;
        private bool falling;
        private bool hasTreeProfile;
        private float visualRadius;
        private float objectHeight;
        private float entryRadius;
        private float treeTrunkTopY;
        private float originalGroundY;
        private float captureStartY;
        private float lastActorContactTime;
        private bool eatingActive;
        private int supportedColliderCount;
        private int unsupportedColliderCount;
        private Vector3 localVisualCenter;
        private Bounds treeLocalBounds;
        private Vector3 commitPosition;

        public float RequiredRadius => requiredRadius;
        public float EntryRadius => entryRadius;
        public int ExperienceReward => Mathf.Max(1, experienceReward);
        public float MassValue => Mathf.Max(0f, massValue);
        public SwallowCategory Category => category;
        public bool IsAvailable => !consumed && !engaged && isActiveAndEnabled;
        public bool IsEngaged => engaged && !consumed;
        public bool IsFalling => falling && !consumed;
        public bool IsEating => eatingActive && !consumed;
        public float VisualRadius => visualRadius > 0f ? visualRadius : Mathf.Max(0.1f, requiredRadius);
        public Vector3 WorldVisualCenter => transform.TransformPoint(localVisualCenter);
        public float ContactExpansion =>
            category == SwallowCategory.Vehicle
                ? Mathf.Max(VisualRadius * 0.82f, EntryRadius * 2f)
                : Mathf.Max(VisualRadius * 0.34f, EntryRadius);

        public void Configure(float radius, int xp, float mass, SwallowCategory swallowCategory)
        {
            requiredRadius = Mathf.Max(0.01f, radius);
            experienceReward = Mathf.Max(1, xp);
            massValue = Mathf.Max(0f, mass);
            category = swallowCategory;
            CalculateVisualRadius();
            CalculateTreeProfile();
        }

        private void Awake()
        {
            CalculateVisualRadius();
            CalculateTreeProfile();
            originalGroundY = transform.position.y;
        }

        public bool CanBeginPartial(HoleActor actor)
        {
            return false;
        }

        public bool TryConsume(HoleActor actor, BlackHoleGameManager activeGame)
        {
            if (consumed || engaged || actor == null || activeGame == null)
            {
                return false;
            }

            if (actor.CurrentRadius < RequiredRadius)
            {
                return false;
            }

            Vector3 targetCenter = WorldVisualCenter;
            Vector2 centerOffset = new Vector2(
                targetCenter.x - actor.transform.position.x,
                targetCenter.z - actor.transform.position.z);
            if (centerOffset.magnitude > actor.CurrentRadius * 0.78f)
            {
                return false;
            }

            engaged = true;
            engagedActor = actor;
            game = activeGame;
            groundColliders = game.GroundColliders;
            commitPosition = GetWorldCenter();
            captureStartY = transform.position.y;
            lastActorContactTime = Time.time;
            eatingActive = false;
            falling = true;

            PreparePhysicsBody();
            SetPhysicsFrozen(false);

            if (falling)
            {
                body.WakeUp();
            }

            return true;
        }

        private void FixedUpdate()
        {
            if (!engaged || consumed || body == null || engagedActor == null)
            {
                return;
            }

            if (game == null || game.State != BlackHoleGameState.Playing)
            {
                SetPhysicsFrozen(true);
                return;
            }

            Vector3 delta = engagedActor.transform.position - transform.position;
            delta.y = 0f;
            float distanceSquared = delta.sqrMagnitude;
            float contactRange = engagedActor.CurrentRadius +
                                 Mathf.Max(1.25f, RequiredRadius * 0.72f);

            if (!falling && distanceSquared > contactRange * contactRange)
            {
                if (Time.time - lastActorContactTime > 0.28f)
                {
                    FreezeAndHold();
                }

                return;
            }

            lastActorContactTime = Time.time;
            SetPhysicsFrozen(false);

            ConstrainCenterToHole();
            ApplyGroundCollisionFit();

            float distance = Mathf.Sqrt(distanceSquared);
            if (!eatingActive && captureStartY - transform.position.y >= 0.5f)
            {
                eatingActive = true;
            }

            if (eatingActive)
            {
                ApplyEatingAttraction(distance, contactRange);
            }

            TryCommitFallenObject();
        }

        private void PreparePhysicsBody()
        {
            Vector3 inheritedVelocity = GetInheritedVelocity();
            DisableGameplayDrivers();
            EnsurePhysicsColliders();

            body = GetComponent<Rigidbody>();
            if (body == null)
            {
                body = gameObject.AddComponent<Rigidbody>();
            }

            body.mass = Mathf.Clamp(MassValue, 1f, 2000f);
            body.drag = category == SwallowCategory.Vehicle
                ? 0.18f
                : category >= SwallowCategory.House ? 2.4f : 1.15f;
            body.angularDrag = category == SwallowCategory.Vehicle
                ? 0.35f
                : category >= SwallowCategory.House ? 2.8f : 1.4f;
            body.useGravity = true;
            body.isKinematic = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.constraints = RigidbodyConstraints.None;
            body.maxAngularVelocity = Mathf.Max(body.maxAngularVelocity, 12f);
            body.sleepThreshold = 0f;
            body.velocity = inheritedVelocity *
                            (category == SwallowCategory.Vehicle ? 0.35f : 1f);
            body.WakeUp();
            IgnoreOverlappingEnvironmentCollisions();
        }

        private void EnsurePhysicsColliders()
        {
            bodyColliders.Clear();

            if (GetComponentsInChildren<Collider>(true).Length == 0)
            {
                if (hasTreeProfile)
                {
                    CreateTreeColliders();
                }
                else
                {
                    CreateCompoundColliders();
                }
            }

            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            bool skippedNonConvexMesh = false;
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider collider = colliders[i];
                if (collider == null || collider.isTrigger)
                {
                    continue;
                }

                MeshCollider meshCollider = collider as MeshCollider;
                if (meshCollider != null && !meshCollider.convex)
                {
                    meshCollider.enabled = false;
                    skippedNonConvexMesh = true;
                    continue;
                }

                collider.enabled = true;
                bodyColliders.Add(collider);
            }

            if (skippedNonConvexMesh)
            {
                AddBoundsProxyCollider();
            }

            if (bodyColliders.Count == 0)
            {
                AddBoundsProxyCollider();
            }
        }

        private void AddBoundsProxyCollider()
        {
            Bounds localBounds = CalculateLocalBounds();
            BoxCollider proxy = gameObject.AddComponent<BoxCollider>();
            proxy.center = localBounds.center;
            proxy.size = Vector3.Max(localBounds.size, Vector3.one * 0.12f);
            bodyColliders.Add(proxy);
        }

        private void CreateTreeColliders()
        {
            float trunkHeight = Mathf.Max(
                entryRadius * 2.1f,
                treeTrunkTopY - treeLocalBounds.min.y);
            float trunkCenterY = treeLocalBounds.min.y + trunkHeight * 0.5f;

            CapsuleCollider trunk = gameObject.AddComponent<CapsuleCollider>();
            trunk.direction = 1;
            trunk.radius = Mathf.Max(0.12f, entryRadius);
            trunk.height = Mathf.Max(trunkHeight, trunk.radius * 2.05f);
            trunk.center = new Vector3(
                treeLocalBounds.center.x,
                trunkCenterY,
                treeLocalBounds.center.z);

            float canopyBottom = Mathf.Clamp(
                treeTrunkTopY,
                treeLocalBounds.min.y + objectHeight * 0.18f,
                treeLocalBounds.max.y - objectHeight * 0.18f);
            float canopyHeight = Mathf.Max(0.2f, treeLocalBounds.max.y - canopyBottom);

            BoxCollider canopy = gameObject.AddComponent<BoxCollider>();
            canopy.center = new Vector3(
                treeLocalBounds.center.x,
                canopyBottom + canopyHeight * 0.5f,
                treeLocalBounds.center.z);
            canopy.size = new Vector3(
                Mathf.Max(0.2f, treeLocalBounds.size.x),
                canopyHeight,
                Mathf.Max(0.2f, treeLocalBounds.size.z));
        }

        private void CreateCompoundColliders()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            Dictionary<Transform, Bounds> groups = new Dictionary<Transform, Bounds>();

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                Bounds localBounds = CalculateRendererLocalBounds(renderer);
                Transform group = FindTopLevelRendererGroup(renderer.transform);
                if (groups.TryGetValue(group, out Bounds groupedBounds))
                {
                    groupedBounds.Encapsulate(localBounds.min);
                    groupedBounds.Encapsulate(localBounds.max);
                    groups[group] = groupedBounds;
                }
                else
                {
                    groups.Add(group, localBounds);
                }
            }

            foreach (Bounds localBounds in groups.Values)
            {
                CreateSegmentedColliderGroup(localBounds);
            }
        }

        private void CreateSegmentedColliderGroup(Bounds localBounds)
        {
            const float targetSliceSize = 1.2f;
            float sizeX = Mathf.Max(0.06f, localBounds.size.x);
            float sizeY = Mathf.Max(0.06f, localBounds.size.y);
            float sizeZ = Mathf.Max(0.06f, localBounds.size.z);
            int slicesX = Mathf.Clamp(Mathf.CeilToInt(sizeX / targetSliceSize), 1, 3);
            int slicesZ = Mathf.Clamp(Mathf.CeilToInt(sizeZ / targetSliceSize), 1, 3);
            Vector3 sliceSize = new Vector3(sizeX / slicesX, sizeY, sizeZ / slicesZ);

            for (int x = 0; x < slicesX; x++)
            {
                for (int z = 0; z < slicesZ; z++)
                {
                    Vector3 center = localBounds.min + new Vector3(
                        sliceSize.x * (x + 0.5f),
                        sizeY * 0.5f,
                        sliceSize.z * (z + 0.5f));
                    BoxCollider proxy = gameObject.AddComponent<BoxCollider>();
                    proxy.center = center;
                    proxy.size = sliceSize;
                }
            }
        }

        private Transform FindTopLevelRendererGroup(Transform rendererTransform)
        {
            Transform current = rendererTransform;
            while (current != null && current != transform)
            {
                if (current.parent == transform)
                {
                    return current;
                }

                current = current.parent;
            }

            return transform;
        }

        private Bounds CalculateRendererLocalBounds(Renderer renderer)
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter != null &&
                filter.sharedMesh != null &&
                filter.sharedMesh.isReadable)
            {
                Mesh mesh = filter.sharedMesh;
                Vector3[] vertices = mesh.vertices;
                Matrix4x4 toRoot = transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                if (vertices.Length > 0)
                {
                    Bounds bounds = new Bounds(
                        toRoot.MultiplyPoint3x4(vertices[0]),
                        Vector3.zero);
                    for (int i = 1; i < vertices.Length; i++)
                    {
                        bounds.Encapsulate(toRoot.MultiplyPoint3x4(vertices[i]));
                    }

                    return bounds;
                }
            }

            Bounds worldBounds = renderer.bounds;
            Bounds localBounds = new Bounds(
                transform.InverseTransformPoint(worldBounds.center),
                Vector3.zero);
            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 corner = worldBounds.center + Vector3.Scale(
                            worldBounds.extents,
                            new Vector3(x, y, z));
                        localBounds.Encapsulate(transform.InverseTransformPoint(corner));
                    }
                }
            }

            return localBounds;
        }

        private void ApplyGroundCollisionFit()
        {
            bool allCollidersFit = true;
            supportedColliderCount = 0;
            unsupportedColliderCount = 0;
            for (int colliderIndex = 0; colliderIndex < bodyColliders.Count; colliderIndex++)
            {
                Collider objectCollider = bodyColliders[colliderIndex];
                if (objectCollider == null)
                {
                    continue;
                }

                bool colliderFits = CanColliderLoseGroundSupport(
                    objectCollider,
                    engagedActor);
                allCollidersFit &= colliderFits;
                if (colliderFits)
                {
                    unsupportedColliderCount++;
                }
                else
                {
                    supportedColliderCount++;
                }

                bool ignoreGround = falling || colliderFits;
                for (int groundIndex = 0; groundIndex < groundColliders.Count; groundIndex++)
                {
                    Collider ground = groundColliders[groundIndex];
                    if (ground != null)
                    {
                        Physics.IgnoreCollision(objectCollider, ground, ignoreGround);
                    }
                }
            }

            if (!falling)
            {
                Vector3 actorPosition = engagedActor.transform.position;
                Vector3 center = body.worldCenterOfMass;
                Vector2 centerOffset = new Vector2(
                    center.x - actorPosition.x,
                    center.z - actorPosition.z);
                bool centerInsideHole =
                    engagedActor.CurrentRadius >= RequiredRadius &&
                    centerOffset.magnitude <= engagedActor.CurrentRadius * 0.88f;
                if (allCollidersFit || centerInsideHole)
                {
                    falling = true;
                    body.WakeUp();
                }
            }
        }

        private void ApplyEatingAttraction(float distance, float contactRange)
        {
            if (body == null || engagedActor == null)
            {
                return;
            }

            Vector3 holePoint = engagedActor.transform.position;
            Vector3 closestPoint = body.ClosestPointOnBounds(holePoint);
            Vector3 towardHole = holePoint - closestPoint;
            towardHole.y = 0f;
            if (towardHole.sqrMagnitude < 0.0001f)
            {
                towardHole = holePoint - body.worldCenterOfMass;
                towardHole.y = 0f;
            }

            float proximity = Mathf.InverseLerp(contactRange, 0f, distance);
            Vector3 attraction = Vector3.zero;
            if (towardHole.sqrMagnitude > 0.0001f)
            {
                attraction = towardHole.normalized * Mathf.Lerp(5f, 18f, proximity);
            }

            attraction += Vector3.down * (falling ? 12f : 5f);
            body.AddForceAtPosition(
                attraction,
                closestPoint,
                ForceMode.Acceleration);

            if (towardHole.sqrMagnitude > 0.01f)
            {
                float supportImbalance = bodyColliders.Count > 0
                    ? unsupportedColliderCount / (float)bodyColliders.Count
                    : 1f;
                Vector3 torqueAxis = Vector3.Cross(
                    Vector3.up,
                    towardHole.normalized);
                float targetAngularSpeed = Mathf.Lerp(
                    0.8f,
                    3.6f,
                    supportImbalance);
                Vector3 targetAngularVelocity = torqueAxis * targetAngularSpeed;
                body.angularVelocity = Vector3.Lerp(
                    body.angularVelocity,
                    targetAngularVelocity,
                    0.28f);
                body.AddTorque(
                    torqueAxis * (8f + supportImbalance * 18f),
                    ForceMode.Acceleration);
            }

            if (body.angularVelocity.sqrMagnitude >
                MaxEatingAngularVelocity * MaxEatingAngularVelocity)
            {
                body.angularVelocity = body.angularVelocity.normalized *
                                       MaxEatingAngularVelocity;
            }
        }

        private bool CanColliderLoseGroundSupport(Collider objectCollider, HoleActor actor)
        {
            Bounds bounds = objectCollider.bounds;
            Vector3 actorPosition = actor.transform.position;
            Vector2 offset = new Vector2(
                bounds.center.x - actorPosition.x,
                bounds.center.z - actorPosition.z);
            float distance = offset.magnitude;
            if (hasTreeProfile)
            {
                float projectedRadius = Mathf.Max(bounds.extents.x, bounds.extents.z);
                return distance + projectedRadius <= actor.CurrentRadius * 0.94f;
            }

            return distance <= actor.CurrentRadius * 0.92f;
        }

        private void ConstrainCenterToHole()
        {
            if (body == null || engagedActor == null)
            {
                return;
            }

            Vector3 actorPosition = engagedActor.transform.position;
            Vector3 center = body.worldCenterOfMass;
            Vector2 offset = new Vector2(
                center.x - actorPosition.x,
                center.z - actorPosition.z);
            float maxOffset = engagedActor.CurrentRadius * 0.76f;
            float distance = offset.magnitude;
            if (distance <= maxOffset || distance < 0.0001f)
            {
                return;
            }

            Vector2 outward = offset / distance;
            float correction = distance - maxOffset;
            Vector3 position = body.position;
            position.x -= outward.x * correction;
            position.z -= outward.y * correction;
            body.position = position;

            Vector3 velocity = body.velocity;
            float outwardVelocity = velocity.x * outward.x + velocity.z * outward.y;
            if (outwardVelocity > 0f)
            {
                velocity.x -= outward.x * outwardVelocity;
                velocity.z -= outward.y * outwardVelocity;
                body.velocity = velocity;
            }

            body.WakeUp();
        }

        private void IgnoreOverlappingEnvironmentCollisions()
        {
            Bounds worldBounds = GetWorldBounds();
            Collider[] overlaps = Physics.OverlapBox(
                worldBounds.center,
                worldBounds.extents + Vector3.one * 0.2f,
                transform.rotation,
                ~0,
                QueryTriggerInteraction.Collide);
            for (int overlapIndex = 0; overlapIndex < overlaps.Length; overlapIndex++)
            {
                Collider other = overlaps[overlapIndex];
                if (other == null ||
                    other.transform == transform ||
                    other.transform.IsChildOf(transform) ||
                    IsGroundCollider(other))
                {
                    continue;
                }

                for (int colliderIndex = 0; colliderIndex < bodyColliders.Count; colliderIndex++)
                {
                    Collider objectCollider = bodyColliders[colliderIndex];
                    if (objectCollider != null)
                    {
                        Physics.IgnoreCollision(objectCollider, other, true);
                    }
                }
            }
        }

        private bool IsGroundCollider(Collider candidate)
        {
            for (int i = 0; i < groundColliders.Count; i++)
            {
                if (groundColliders[i] == candidate)
                {
                    return true;
                }
            }

            return false;
        }

        private void TryCommitFallenObject()
        {
            if (!falling)
            {
                return;
            }

            if (transform.position.y > captureStartY - 4f)
            {
                return;
            }

            consumed = true;
            falling = false;
            engaged = false;

            for (int i = 0; i < bodyColliders.Count; i++)
            {
                if (bodyColliders[i] != null)
                {
                    bodyColliders[i].enabled = false;
                }
            }

            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            game.CommitConsume(engagedActor, this, commitPosition);
            Destroy(gameObject);
        }

        private void FreezeAndHold()
        {
            if (body == null || consumed || falling)
            {
                return;
            }

            if (!body.isKinematic)
            {
                body.velocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
            }
        }

        private void SetPhysicsFrozen(bool frozen)
        {
            if (body == null)
            {
                return;
            }

            if (frozen)
            {
                if (!body.isKinematic)
                {
                    body.velocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                    body.isKinematic = true;
                }

                return;
            }

            body.WakeUp();
            if (body.isKinematic)
            {
                body.isKinematic = false;
                body.WakeUp();
            }
        }

        private void DisableGameplayDrivers()
        {
            Animator[] animators = GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                animators[i].enabled = false;
            }

            CityVehicleMover[] vehicles = GetComponentsInChildren<CityVehicleMover>(true);
            for (int i = 0; i < vehicles.Length; i++)
            {
                vehicles[i].enabled = false;
            }

            CityAnimatedPedestrian[] animatedPeople = GetComponentsInChildren<CityAnimatedPedestrian>(true);
            for (int i = 0; i < animatedPeople.Length; i++)
            {
                animatedPeople[i].enabled = false;
            }

            CityPedestrianWalker[] simplePeople = GetComponentsInChildren<CityPedestrianWalker>(true);
            for (int i = 0; i < simplePeople.Length; i++)
            {
                simplePeople[i].enabled = false;
            }
        }

        private Vector3 GetInheritedVelocity()
        {
            CityVehicleMover[] vehicles = GetComponentsInChildren<CityVehicleMover>(true);
            if (vehicles.Length > 0 && vehicles[0] != null)
            {
                return vehicles[0].transform.forward * Mathf.Max(0f, vehicles[0].speed);
            }

            return Vector3.zero;
        }

        private float GetAbsorbDuration()
        {
            switch (category)
            {
                case SwallowCategory.Debris:
                    return 0.38f;
                case SwallowCategory.Person:
                    return 0.46f;
                case SwallowCategory.StreetProp:
                    return 0.5f;
                case SwallowCategory.Vegetation:
                    return 0.7f;
                case SwallowCategory.Vehicle:
                    return 0.9f;
                case SwallowCategory.House:
                    return 1.2f;
                case SwallowCategory.Commercial:
                    return 1.45f;
                case SwallowCategory.Residential:
                    return 1.7f;
                case SwallowCategory.Landmark:
                    return 2.3f;
                default:
                    return 0.25f;
            }
        }

        private void CalculateVisualRadius()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                visualRadius = Mathf.Max(0.2f, requiredRadius);
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            objectHeight = Mathf.Max(0.2f, bounds.size.y);
            float maxHorizontalExtent = Mathf.Max(bounds.extents.x, bounds.extents.z);
            float footprintEquivalentRadius = Mathf.Sqrt(
                Mathf.Max(0.01f, bounds.size.x * bounds.size.z)) * 0.5f;
            visualRadius = Mathf.Max(
                Mathf.Max(0.12f, footprintEquivalentRadius),
                maxHorizontalExtent * 1.04f);
            requiredRadius = visualRadius;
            localVisualCenter = transform.InverseTransformPoint(bounds.center);
            originalGroundY = transform.position.y;
        }

        private void CalculateTreeProfile()
        {
            hasTreeProfile = gameObject.name.IndexOf(
                "Tree",
                StringComparison.OrdinalIgnoreCase) >= 0;
            if (!hasTreeProfile)
            {
                entryRadius = visualRadius * 0.25f;
                return;
            }

            List<Vector3> points = CollectLocalMeshPoints();
            if (points.Count == 0)
            {
                treeLocalBounds = CalculateLocalBounds();
                entryRadius = Mathf.Clamp(visualRadius * 0.24f, 0.18f, 1.1f);
                treeTrunkTopY = treeLocalBounds.min.y + objectHeight * 0.3f;
                return;
            }

            treeLocalBounds = new Bounds(points[0], Vector3.zero);
            for (int i = 1; i < points.Count; i++)
            {
                treeLocalBounds.Encapsulate(points[i]);
            }

            float[] bandRadii = new float[MeshRadiusBands];
            Vector2 center = new Vector2(treeLocalBounds.center.x, treeLocalBounds.center.z);
            float height = Mathf.Max(0.01f, treeLocalBounds.size.y);
            for (int i = 0; i < points.Count; i++)
            {
                float normalizedY = Mathf.InverseLerp(
                    treeLocalBounds.min.y,
                    treeLocalBounds.max.y,
                    points[i].y);
                int band = Mathf.Clamp(
                    Mathf.FloorToInt(normalizedY * MeshRadiusBands),
                    0,
                    MeshRadiusBands - 1);
                Vector2 offset = new Vector2(points[i].x, points[i].z) - center;
                bandRadii[band] = Mathf.Max(bandRadii[band], offset.magnitude);
            }

            float lowerRadius = Mathf.Max(bandRadii[0], bandRadii[1]);
            entryRadius = Mathf.Clamp(lowerRadius, 0.12f, visualRadius * 0.38f);

            int trunkBand = MeshRadiusBands;
            float canopyThreshold = Mathf.Max(entryRadius * 1.55f, entryRadius + 0.45f);
            for (int band = 1; band < MeshRadiusBands; band++)
            {
                if (bandRadii[band] > canopyThreshold)
                {
                    trunkBand = band;
                    break;
                }
            }

            if (trunkBand >= MeshRadiusBands)
            {
                trunkBand = Mathf.Clamp(Mathf.CeilToInt(MeshRadiusBands * 0.32f), 2, 5);
            }

            treeTrunkTopY = treeLocalBounds.min.y +
                            height * (trunkBand / (float)MeshRadiusBands);
        }

        private List<Vector3> CollectLocalMeshPoints()
        {
            List<Vector3> points = new List<Vector3>();
            MeshFilter[] filters = GetComponentsInChildren<MeshFilter>(true);
            for (int filterIndex = 0; filterIndex < filters.Length; filterIndex++)
            {
                MeshFilter filter = filters[filterIndex];
                Mesh mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable)
                {
                    continue;
                }

                Vector3[] vertices = mesh.vertices;
                Matrix4x4 toRoot = transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int vertexIndex = 0; vertexIndex < vertices.Length; vertexIndex++)
                {
                    points.Add(toRoot.MultiplyPoint3x4(vertices[vertexIndex]));
                }
            }

            return points;
        }

        private Bounds CalculateLocalBounds()
        {
            List<Vector3> meshPoints = CollectLocalMeshPoints();
            if (meshPoints.Count > 0)
            {
                Bounds meshBounds = new Bounds(meshPoints[0], Vector3.zero);
                for (int i = 1; i < meshPoints.Count; i++)
                {
                    meshBounds.Encapsulate(meshPoints[i]);
                }

                return meshBounds;
            }

            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return new Bounds(Vector3.zero, Vector3.one);
            }

            Bounds localBounds = new Bounds(
                transform.InverseTransformPoint(renderers[0].bounds.center),
                Vector3.zero);
            for (int i = 0; i < renderers.Length; i++)
            {
                Bounds worldBounds = renderers[i].bounds;
                for (int x = -1; x <= 1; x += 2)
                {
                    for (int y = -1; y <= 1; y += 2)
                    {
                        for (int z = -1; z <= 1; z += 2)
                        {
                            Vector3 corner = worldBounds.center + Vector3.Scale(
                                worldBounds.extents,
                                new Vector3(x, y, z));
                            localBounds.Encapsulate(transform.InverseTransformPoint(corner));
                        }
                    }
                }
            }

            return localBounds;
        }

        private Bounds GetWorldBounds()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return new Bounds(transform.position, Vector3.one * 0.2f);
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
        }

        private Vector3 GetWorldCenter()
        {
            return GetWorldBounds().center;
        }
    }
}
