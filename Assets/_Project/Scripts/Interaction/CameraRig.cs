using SynapseWorld.Habitat;
using SynapseWorld.Interaction.Configs;
using SynapseWorld.Organisms;
using UnityEngine;
using VContainer.Unity;

namespace SynapseWorld.Interaction
{
    // The view is a turntable: a centre, a distance from it, and two angles. The centre always lies on what is being
    // looked at, so every movement means the same thing at any magnification:
    //   turning goes round what is in the middle of the picture;
    //   the wheel goes to what is under the pointer, by a share of the distance left, so it slows down on approach;
    //   dragging the view holds what was taken hold of under the pointer.
    // Pinned, the centre is the animal and the view turns freely all the way round it, from below as well.
    //
    // Nothing in the tank pushes the camera. What comes too close to the lens dissolves instead (see ICameraLens), so
    // the view never jumps because a leaf got behind it.
    internal sealed class CameraRig : ICameraRig, ICameraMotion, IViewport, ILateTickable
    {
        private const float FlightSeconds = 0.75f;
        private const float FollowSeconds = 0.11f;
        private const float SameGestureSeconds = 0.35f;
        private const float SameGesturePixels = 10f;
        private const float AnimalPixels = 14f;
        private const float FreePitchMin = -20f;
        private const float PitchMax = 89f;
        private const float BenchTop = -5f;

        private readonly InteractionConfig _config;
        private readonly IOrganismRegistry _registry;
        private readonly IHabitatLayout _layout;
        private readonly ICameraLens _lens;
        private readonly int _sceneMask;
        private readonly PointTracker _tracker = new PointTracker(FollowSeconds);

        private Vector3 _centre;
        private float _distance, _yaw, _pitch;
        // Where turning and the pinned distance are heading; the view eases into them.
        private float _distanceGoal, _yawGoal, _pitchGoal;

        private IOrganism _followed;
        private IOrganism _attended;

        // The zoom still to be made, as the log of a ratio of distances, and the point it is made about.
        private float _zoomLeft;
        private Vector3 _zoomAnchor;
        private Vector2 _zoomScreen;
        private float _zoomTime = float.NegativeInfinity;
        private float _panDepth;

        // A flight from one view to another. Any movement of the hand ends it where it is.
        private float _flight = 1f;
        private Vector3 _fromCentre, _toCentre;
        private float _fromDistance, _fromYaw, _fromPitch;

        public CameraRig(InteractionConfig config, Camera camera, IOrganismRegistry registry, IHabitatLayout layout, ICameraLens lens)
        {
            _config = config;
            Camera = camera;
            _registry = registry;
            _layout = layout;
            _lens = lens;
            _sceneMask = LayerMask.GetMask(HabitatLayers.Habitat);
            Overview();
            _flight = 1f;
            _centre = _toCentre;
            _distance = _distanceGoal;
            _yaw = _yawGoal;
            _pitch = _pitchGoal;
            Apply(0f);
        }

        public Camera Camera { get; }

        public float Distance => _distance;

        public bool IsFollowing => _followed != null;

        public bool Shown
        {
            get => Camera.enabled;
            set => Camera.enabled = value;
        }

        public IOrganism Followed => _followed;

        private Vector3 Forward => Quaternion.Euler(_pitch, _yaw, 0f) * Vector3.forward;

        private Vector3 Eye => _centre - Forward * _distance;

        public void SetArea(Rect pixels)
        {
            if (Screen.width <= 0 || Screen.height <= 0 || pixels.width < 16f || pixels.height < 16f) return;
            Camera.rect = new Rect(pixels.x / Screen.width, pixels.y / Screen.height, pixels.width / Screen.width, pixels.height / Screen.height);
        }

        public void Focus(Vector3 point, float distance)
        {
            _followed = null;
            _attended = null;
            FlyTo(point, Mathf.Clamp(distance, _config.MinDistance, _config.MaxDistance), _yaw, Mathf.Clamp(_pitch, 12f, 70f));
        }

        public void Attend(IOrganism organism) => _attended = organism;

        public void Follow(IOrganism organism)
        {
            _followed = organism;
            if (organism == null) return;
            _attended = null;
            _tracker.Start(organism.Position);
            FlyTo(organism.Position, organism.Species.BodyLength * 6f, _yaw, Mathf.Clamp(_pitch, 15f, 50f));
        }

        public void StopFollowing()
        {
            _followed = null;
            Settle();
        }

        public void Overview()
        {
            _followed = null;
            _attended = null;
            FlyTo(_config.OverviewPivot, _config.OverviewDistance, _config.OverviewAngles.y, _config.OverviewAngles.x);
        }

        public void BeginOrbit()
        {
            Settle();
            if (_followed == null) Recentre(DepthAhead());
        }

        public void Orbit(Vector2 pixels)
        {
            // Half a turn for a drag across the height of the view, on any display.
            var degrees = 180f / Mathf.Max(200f, Camera.pixelHeight);
            _yawGoal += pixels.x * degrees;
            _pitchGoal = Mathf.Clamp(_pitchGoal - pixels.y * degrees, _followed != null ? -PitchMax : FreePitchMin, PitchMax);
        }

        public void BeginPan(Vector2 screen)
        {
            _followed = null;
            Settle();
            _panDepth = DepthOf(Anchor(screen));
        }

        public void Pan(Vector2 pixels)
        {
            var perPixel = 2f * _panDepth * Mathf.Tan(Camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Camera.pixelHeight);
            var rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Move(-(rotation * new Vector3(pixels.x, pixels.y, 0f)) * perPixel);
        }

        public void Zoom(float notches, Vector2 screen)
        {
            if (Mathf.Abs(notches) < 1e-4f) return;
            if (_flight < 1f) Settle();
            if (_followed != null)
            {
                var nearest = Nearest(_followed);
                _distanceGoal = Mathf.Clamp(_distanceGoal * Mathf.Exp(-notches * Step(_distanceGoal / nearest)), nearest, _config.MaxDistance * 0.5f);
                return;
            }

            // One turn of the wheel is one gesture toward one point. Looking for the point again at every notch would
            // make the view swerve whenever a nearer blade or a farther wall came under the pointer.
            var now = Time.unscaledTime;
            if (now - _zoomTime > SameGestureSeconds || Vector2.Distance(screen, _zoomScreen) > SameGesturePixels)
            {
                _zoomAnchor = Anchor(screen);
                _zoomScreen = screen;
                _yawGoal = _yaw;
                _pitchGoal = _pitch;
                Recentre(DepthOf(_zoomAnchor));
            }

            _zoomTime = now;
            var reach = Vector3.Distance(Eye, _zoomAnchor);
            var left = reach * Mathf.Exp(_zoomLeft);
            var wanted = Mathf.Clamp(left * Mathf.Exp(-notches * Step(left / _config.MinDistance)), _config.MinDistance, _config.MaxDistance);
            _zoomLeft = Mathf.Log(wanted / Mathf.Max(1e-4f, reach));
        }

        public void Glide(Vector3 direction, float seconds)
        {
            _followed = null;
            if (_flight < 1f) Settle();
            var flat = Quaternion.Euler(0f, _yaw, 0f);
            Move(flat * new Vector3(direction.x, 0f, direction.z) * (_distance * seconds) + Vector3.up * (direction.y * _distance * seconds));
        }

        public void LateTick()
        {
            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_followed != null && !IsAlive(_followed)) StopFollowing();
            if (_attended != null && !IsAlive(_attended)) _attended = null;
            if (_followed != null) _tracker.Follow(_followed.Position, dt);

            if (_flight < 1f) Fly(dt);
            else Ease(dt);
            Apply(dt);
        }

        // How much of the distance one notch of the wheel covers: a fifth from afar, a twentieth close to the subject.
        private float Step(float timesNearest) => Mathf.Lerp(0.05f, _config.ZoomPerNotch, Mathf.Clamp01(Mathf.Log(Mathf.Max(1f, timesNearest)) / Mathf.Log(30f)));

        private static float Nearest(IOrganism organism) => organism.Species.BodyLength * 1.3f;

        private void FlyTo(Vector3 centre, float distance, float yaw, float pitch)
        {
            _zoomLeft = 0f;
            _fromCentre = _centre;
            _fromDistance = Mathf.Max(0.01f, _distance);
            _fromYaw = _yaw;
            _fromPitch = _pitch;
            _toCentre = centre;
            _distanceGoal = distance;
            _yawGoal = _yaw + Mathf.DeltaAngle(_yaw, yaw);
            _pitchGoal = pitch;
            _flight = 0f;
        }

        // Stops whatever the view was still doing, exactly where it is now.
        private void Settle()
        {
            _flight = 1f;
            _zoomLeft = 0f;
            _distanceGoal = _distance;
            _yawGoal = _yaw;
            _pitchGoal = _pitch;
        }

        private void Fly(float dt)
        {
            _flight = Mathf.Min(1f, _flight + dt / FlightSeconds);
            var t = _flight * _flight * _flight * (_flight * (_flight * 6f - 15f) + 10f);
            _centre = Vector3.Lerp(_fromCentre, _followed != null ? _tracker.Position : _toCentre, t);
            _distance = Mathf.Exp(Mathf.Lerp(Mathf.Log(_fromDistance), Mathf.Log(_distanceGoal), t));
            _yaw = Mathf.Lerp(_fromYaw, _yawGoal, t);
            _pitch = Mathf.Lerp(_fromPitch, _pitchGoal, t);
        }

        private void Ease(float dt)
        {
            var k = 1f - Mathf.Exp(-dt / _config.SmoothingSeconds);
            _yaw = Mathf.Lerp(_yaw, _yawGoal, k);
            _pitch = Mathf.Lerp(_pitch, _pitchGoal, k);
            if (_followed != null)
            {
                _centre = _tracker.Position;
                _distance = Mathf.Exp(Mathf.Lerp(Mathf.Log(_distance), Mathf.Log(_distanceGoal), k));
                return;
            }

            if (Mathf.Abs(_zoomLeft) < 1e-4f)
            {
                _zoomLeft = 0f;
                return;
            }

            // The whole view is scaled about the point under the pointer, a little each frame: the camera travels a
            // straight line to it, and the point does not move on screen.
            var step = _zoomLeft * k;
            _zoomLeft -= step;
            var s = Mathf.Exp(step);
            _centre = _zoomAnchor + (_centre - _zoomAnchor) * s;
            _distance = _distanceGoal = _distance * s;
            if (s <= 1f) return;
            // Far enough out, the tank comes back to the middle of the picture.
            var far = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_config.OverviewDistance * 0.45f, _config.OverviewDistance, _distance));
            _centre = Vector3.Lerp(_centre, _config.OverviewPivot, far * Mathf.Clamp01((s - 1f) * 3f));
        }

        private void Move(Vector3 offset)
        {
            var b = _layout.Interior;
            var p = _centre + offset;
            _centre = new Vector3(Mathf.Clamp(p.x, b.min.x - 40f, b.max.x + 40f), Mathf.Clamp(p.y, b.min.y - 10f, b.max.y + 40f), Mathf.Clamp(p.z, b.min.z - 40f, b.max.z + 40f));
        }

        // Puts the centre of the turntable at another depth along the line of sight. The picture does not change.
        private void Recentre(float depth)
        {
            var eye = Eye;
            _distance = _distanceGoal = Mathf.Clamp(depth, _config.MinDistance * 0.5f, _config.MaxDistance);
            _centre = eye + Forward * _distance;
        }

        private float DepthOf(Vector3 point) => Mathf.Max(0.05f, Vector3.Dot(point - Eye, Forward));

        // How far away is what the middle of the picture shows. Where it shows nothing, the far side of the tank.
        private float DepthAhead()
        {
            var ray = new Ray(Eye, Forward);
            if (Physics.Raycast(ray, out var hit, 5000f, _sceneMask, QueryTriggerInteraction.Ignore)) return hit.distance;
            var bounds = _layout.Interior;
            return bounds.IntersectRay(ray, out var enter) ? Mathf.Max(enter, 0f) + bounds.extents.z : _distance;
        }

        // What the pointer is on, as a point: an animal beside it, else the surface behind it, else the same depth as
        // the centre. Grass is looked through: between two blades the point would jump from near to far.
        private Vector3 Anchor(Vector2 screen)
        {
            var best = AnimalPixels;
            IOrganism near = null;
            var organisms = _registry.Organisms;
            for (var i = 0; i < organisms.Count; i++)
            {
                var p = Camera.WorldToScreenPoint(organisms[i].Position);
                if (p.z <= 0f) continue;
                var d = Vector2.Distance(screen, p);
                if (d >= best) continue;
                best = d;
                near = organisms[i];
            }

            _attended = near;
            if (near != null) return near.Position;
            var ray = Camera.ScreenPointToRay(screen);
            if (Physics.Raycast(ray, out var hit, 5000f, _sceneMask, QueryTriggerInteraction.Ignore)) return hit.point;
            return new Plane(Forward, _centre).Raycast(ray, out var along) ? ray.GetPoint(along) : _centre;
        }

        private bool IsAlive(IOrganism organism)
        {
            var organisms = _registry.Organisms;
            for (var i = 0; i < organisms.Count; i++) if (organisms[i] == organism) return true;
            return false;
        }

        private void Apply(float dt)
        {
            if (_followed == null) StayAboveGround(dt);
            var rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            var forward = rotation * Vector3.forward;
            var eye = _centre - forward * _distance;
            Camera.transform.SetPositionAndRotation(eye, rotation);

            var subject = _followed ?? _attended;
            var depth = _distance;
            var radius = 0f;
            if (_followed != null) radius = Mathf.Max(0.25f, _followed.Species.BodyLength * 0.75f);
            if (subject != null)
            {
                var ahead = Vector3.Dot(subject.Position - eye, forward);
                if (ahead > 0f) depth = ahead;
            }

            _lens.Look(subject != null ? subject.Position : _centre, radius, depth, dt);
        }

        // A free view stays above the soil: turned down to it, it slides along the ground instead of going under.
        private void StayAboveGround(float dt)
        {
            var lowest = LowestPitch(_pitch);
            if (lowest <= _pitch) return;
            _pitchGoal = Mathf.Max(_pitchGoal, lowest);
            _pitch = dt <= 0f ? lowest : Mathf.Lerp(_pitch, lowest, 1f - Mathf.Exp(-dt / 0.05f));
        }

        private float LowestPitch(float pitch)
        {
            for (var i = 0; i < 4; i++)
            {
                var eye = _centre - Quaternion.Euler(pitch, _yaw, 0f) * Vector3.forward * _distance;
                var floor = Floor(eye) + Mathf.Max(0.3f, _distance * 0.02f);
                if (eye.y >= floor) break;
                var needed = Mathf.Asin(Mathf.Clamp((floor - _centre.y) / _distance, -1f, 1f)) * Mathf.Rad2Deg;
                if (needed <= pitch + 0.01f) break;
                pitch = Mathf.Min(needed, PitchMax);
            }

            return pitch;
        }

        // The soil inside the tank, the bench outside, and a slope between the two.
        private float Floor(Vector3 eye)
        {
            var b = _layout.Interior;
            var dx = Mathf.Max(0f, Mathf.Max(b.min.x - eye.x, eye.x - b.max.x));
            var dz = Mathf.Max(0f, Mathf.Max(b.min.z - eye.z, eye.z - b.max.z));
            var outside = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz) / 25f);
            if (outside >= 1f) return BenchTop;
            var ground = _layout.GroundHeight(Mathf.Clamp(eye.x, b.min.x, b.max.x), Mathf.Clamp(eye.z, b.min.z, b.max.z));
            return Mathf.Lerp(ground, BenchTop, Mathf.SmoothStep(0f, 1f, outside));
        }
    }
}
