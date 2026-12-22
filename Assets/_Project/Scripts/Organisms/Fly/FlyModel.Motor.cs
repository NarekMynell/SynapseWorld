using SynapseWorld.Habitat;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    // The nerve-cord stand-in: fixed gains from descending firing rates (Hz) to walking speed (mm/s), turning
    // (degrees per second) and the stereotyped motor programs. No random numbers and no decisions.
    internal sealed partial class FlyModel
    {
        private const float WalkSpeedMax = 24f;
        // Forward descending drive at which the stepping rhythm starts, stops and reaches full speed. Starting above
        // where it stops is the bistability of a rhythm generator; it is what makes walking come in bouts.
        private const float WalkOnHz = 14f;
        private const float WalkOffHz = 9f;
        private const float WalkFullHz = 45f;
        // Rotation per unit of left-right firing difference: DNa02 is the high-gain steering cell, DNa01 the low-gain one.
        private const float TurnHighGain = 5f;
        private const float TurnLowGain = 2f;
        private const float TurnMax = 320f;
        private const float PivotThreshold = 120f;
        private const float BackwardOnHz = 8f;
        private const float BackwardSpeed = 9f;
        private const float EscapeHz = 40f;
        private const float FeedOnHz = 20f;
        private const float FeedOffHz = 8f;
        private const float GroomOnHz = 12f;
        private const float GroomOffHz = 5f;
        private const float BaselineSeconds = 30f;
        private const float FlightSpeed = 110f;
        private const float Gravity = 9810f;
        private const float StrideLength = 1.9f;
        private const float SwingFraction = 0.42f;
        private const float BodyRadius = 0.9f;
        // How far to the side of its middle a fly finds a hold for its feet, mm.
        private const float StanceRadius = 0.6f;
        // How far below the reach of its proboscis a fly can bring its mouth by bowing, mm, and how fast it bows.
        private const float DeepestReach = 0.3f;
        private const float BowSpeed = 60f;
        // Legs slip on a water film: a fly on water moves at a fraction of its walking speed.
        private const float WaterTraction = 0.3f;
        // A footing that turns this many degrees within a couple of millimetres of walking is a stem or a blade
        // thinner than the fly's stance: there is room to walk along it, not round it.
        private const float ThinFootingTurn = 100f;
        private const float ThinFootingLength = 2f;
        // How far in from the glass a fly sets its feet when it steps off a pane onto the ground.
        private const float SeamStep = 1.2f;

        private readonly bool[] _swing = new bool[6];
        private readonly Vector3[] _swingFrom = new Vector3[6];
        private readonly Vector3[] _swingTo = new Vector3[6];
        private int[] _forwardCruise, _forwardPursuit, _backwardDn, _steerHighLeft, _steerHighRight, _steerLowLeft, _steerLowRight, _giantFibre, _groomingDn, _proboscisMn;
        private float _forward, _backward, _turnDemand, _steerBaseline, _escape, _groom, _feed;
        private float _walkSpeed, _turn, _gaitPhase, _airTime, _bow;
        private Vector3 _footingNormal = Vector3.up;
        private Vector3 _footingRotation;
        private bool _stepping, _feeding, _grooming, _falling;

        private void SetUpMotor(IConnectome c)
        {
            _forwardPursuit = Concat(CellGroups.OrEmpty(c, "dn.DNp09.L"), CellGroups.OrEmpty(c, "dn.DNp09.R"));
            _forwardCruise = Concat(CellGroups.OrEmpty(c, "dn.DNg100.L"), CellGroups.OrEmpty(c, "dn.DNg100.R"));
            _backwardDn = Concat(CellGroups.OrEmpty(c, "dn.MDN.L"), CellGroups.OrEmpty(c, "dn.MDN.R"));
            _steerHighLeft = CellGroups.OrEmpty(c, "dn.DNa02.L");
            _steerHighRight = CellGroups.OrEmpty(c, "dn.DNa02.R");
            _steerLowLeft = CellGroups.OrEmpty(c, "dn.DNa01.L");
            _steerLowRight = CellGroups.OrEmpty(c, "dn.DNa01.R");
            _giantFibre = Concat(CellGroups.OrEmpty(c, "dn.DNp01.L"), CellGroups.OrEmpty(c, "dn.DNp01.R"));
            _groomingDn = CellGroups.OrEmpty(c, "dn.antennalGrooming");
            _proboscisMn = CellGroups.OrEmpty(c, "motor.MN9");

            _channels.Add(new NeuralChannel("Forward DNs", "DNp09, DNg100", NeuralChannelKind.Motor, Concat(_forwardPursuit, _forwardCruise)));
            _channels.Add(new NeuralChannel("Moonwalker DNs", "MDN, backward walking", NeuralChannelKind.Motor, _backwardDn));
            _channels.Add(new NeuralChannel("Steering DNs left", "DNa02, DNa01", NeuralChannelKind.Motor, Concat(_steerHighLeft, _steerLowLeft)));
            _channels.Add(new NeuralChannel("Steering DNs right", "DNa02, DNa01", NeuralChannelKind.Motor, Concat(_steerHighRight, _steerLowRight)));
            _channels.Add(new NeuralChannel("Giant fibre", "DNp01, escape take-off", NeuralChannelKind.Motor, _giantFibre));
            _channels.Add(new NeuralChannel("Antennal grooming DNs", "aDN", NeuralChannelKind.Motor, _groomingDn));
            _channels.Add(new NeuralChannel("MN9", "proboscis extension", NeuralChannelKind.Motor, _proboscisMn));
        }

        private void ReadDescendingDrive(float dt)
        {
            _forward = CellGroups.MeanOutput(_network, _forwardPursuit) + CellGroups.MeanOutput(_network, _forwardCruise);
            _backward = CellGroups.MeanOutput(_network, _backwardDn);
            _escape = CellGroups.MeanOutput(_network, _giantFibre);
            _groom = CellGroups.MeanOutput(_network, _groomingDn);
            _feed = CellGroups.MeanOutput(_network, _proboscisMn);

            // Positive is a turn to the right: each steering cell turns the fly toward its own side.
            var steer = TurnHighGain * (CellGroups.MeanOutput(_network, _steerHighRight) - CellGroups.MeanOutput(_network, _steerHighLeft))
                        + TurnLowGain * (CellGroups.MeanOutput(_network, _steerLowRight) - CellGroups.MeanOutput(_network, _steerLowLeft));
            // The two hemispheres of the reconstruction are not equally complete, which leaves a constant left-right
            // offset. Steering is read against its own slow average, so only changes turn the fly.
            _steerBaseline += (steer - _steerBaseline) * (1f - Mathf.Exp(-dt / BaselineSeconds));
            _turnDemand = Mathf.Clamp(steer - _steerBaseline, -TurnMax, TurnMax);
        }

        private void Walk(float dt)
        {
            if (_escape > EscapeHz)
            {
                TakeOff(true);
                return;
            }

            _feeding = _feed > FeedOnHz || _feeding && _feed > FeedOffHz;
            _grooming = !_feeding && (_groom > GroomOnHz || _grooming && _groom > GroomOffHz);
            ReachForFood(dt);
            Grooming = Mathf.MoveTowards(Grooming, _grooming ? 1f : 0f, dt * 5f);

            // A fly with its proboscis on the food or its front legs at its antennae is not walking.
            var held = Proboscis > 0.4f || Grooming > 0.4f;
            var speed = 0f;
            if (held)
            {
                _stepping = false;
            }
            else if (_backward > BackwardOnHz)
            {
                speed = -BackwardSpeed * Mathf.Clamp01(_backward / 40f);
            }
            else
            {
                _stepping = _forward > WalkOnHz || _stepping && _forward > WalkOffHz;
                if (_stepping) speed = WalkSpeedMax * Mathf.Lerp(0.25f, 1f, Mathf.InverseLerp(WalkOffHz, WalkFullHz, _forward));
            }

            var pivot = !held && (Mathf.Abs(speed) > 0f || Mathf.Abs(_turnDemand) > PivotThreshold);
            var traction = _underfoot == SurfaceMedium.Water ? WaterTraction : 1f;
            _walkSpeed = Mathf.MoveTowards(_walkSpeed, speed * traction, dt * 120f);
            _turn = Mathf.Lerp(_turn, pivot ? _turnDemand * traction : 0f, 1f - Mathf.Exp(-dt / 0.08f));
            var moving = Mathf.Abs(_walkSpeed) > 0.3f || Mathf.Abs(_turn) > 8f;

            if (!FollowSurface(dt)) return;
            if (moving) StepLegs(dt);
            else PlantLegs(dt);
            _speed = Mathf.Abs(_walkSpeed);

            if (_feeding)
            {
                _state = FlyState.Feeding;
                Behaviour = _mouthSugar > 5f ? "Feeding" : "Proboscis extended";
                if (_mouthSugar > 5f && _items.TryFind(Mouth, 0.8f, out var food))
                {
                    food.Consume(dt * 0.0005f);
                    _hunger = Mathf.Max(0f, _hunger - dt / MealSeconds);
                }
            }
            else if (_grooming)
            {
                _state = FlyState.Grooming;
                Behaviour = "Grooming antennae";
            }
            else if (moving)
            {
                _state = FlyState.Walking;
                Behaviour = _walkSpeed < -0.3f ? "Walking backward" : Mathf.Abs(_walkSpeed) < 0.3f ? "Turning on the spot" : Mathf.Abs(_turn) > 90f ? "Walking, turning" : "Walking";
                if (_underfoot == SurfaceMedium.Water) Behaviour = "On the water surface";
            }
            else
            {
                _state = FlyState.Standing;
                Behaviour = _underfoot == SurfaceMedium.Water ? "Standing on the water surface" : "Standing";
            }
        }

        // Where the labellum is.
        private Vector3 Mouth => _position + _rotation * Quaternion.Euler(_bow, 0f, 0f) * FlyAnatomy.Labellum(Proboscis);

        // The proboscis goes down until the labellum touches; to food that lies lower than it reaches, the fly bows.
        private void ReachForFood(float dt)
        {
            var extension = 0f;
            var bow = 0f;
            if (_feeding)
            {
                var from = _position + _rotation * FlyAnatomy.Labellum(0f);
                var way = _position + _rotation * FlyAnatomy.Labellum(1f) - from;
                var length = way.magnitude;
                extension = 1f;
                if (_surface.Cast(from, way / length, length + DeepestReach, true, out var food))
                {
                    var depth = Vector3.Distance(from, food.Point);
                    extension = Mathf.Clamp(depth / length, 0.55f, 1f);
                    bow = Mathf.Asin(Mathf.Clamp01((depth - length) / FlyAnatomy.Labellum(1f).z)) * Mathf.Rad2Deg;
                }
            }

            Proboscis = Mathf.MoveTowards(Proboscis, extension, dt * 6f);
            _bow = Mathf.MoveTowards(_bow, bow, dt * BowSpeed);
        }

        // Moves the body over whatever it stands on, at any orientation. False when the fly lost its footing.
        private bool FollowSurface(float dt)
        {
            var from = _position;
            var facing = _rotation;
            if (!Advance(dt)) return false;
            StayAfloat();
            StayOnTheSoil();
            if (Inside(_position)) return true;
            // A step that would leave the tank is a step into the seam between two panes: the fly stays where it was
            // and feels the bump.
            _position = from;
            _rotation = facing;
            _walkSpeed = 0f;
            _bristleTouch = Mathf.Max(_bristleTouch, 0.3f);
            return true;
        }

        // Surface tension carries a fly. Its feet rest on the film and cannot be walked down through it, whatever the
        // bank, the stone or the glass it was on does below the waterline.
        private void StayAfloat()
        {
            var up = _rotation * Vector3.up;
            var feet = _position - up * FlyAnatomy.StandHeight;
            // Hanging under a leaf or a stone the body is lower than the feet, so both are looked at.
            if (_layout.IsSubmerged(_position)) feet = _position;
            else if (!_layout.IsSubmerged(feet)) return;
            var heading = Vector3.ProjectOnPlane(_rotation * Vector3.forward, Vector3.up);
            if (heading.sqrMagnitude < 1e-4f) heading = Vector3.ProjectOnPlane(up, Vector3.up);
            if (heading.sqrMagnitude < 1e-4f) heading = Vector3.forward;
            _rotation = Quaternion.LookRotation(heading.normalized, Vector3.up);
            _position = new Vector3(feet.x, _layout.WaterLevel + FlyAnatomy.StandHeight, feet.z);
            _underfoot = SurfaceMedium.Water;
        }

        // The soil is solid all the way to the glass, whatever seam the meshes leave there: a fly that walks down a pane
        // steps onto the ground where the pane meets it instead of going on down between the two.
        private void StayOnTheSoil()
        {
            if (_position.y >= _layout.GroundHeight(_position.x, _position.z)) return;
            var inward = Vector3.ProjectOnPlane(_layout.Interior.center - _position, Vector3.up);
            var at = _position + (inward.sqrMagnitude > 1e-4f ? inward.normalized * SeamStep : Vector3.zero);
            at.y = _layout.GroundHeight(at.x, at.z);
            var heading = Vector3.ProjectOnPlane(_rotation * Vector3.forward, Vector3.up);
            if (heading.sqrMagnitude < 1e-4f) heading = inward.sqrMagnitude > 1e-4f ? inward : Vector3.forward;
            if (_layout.IsSubmerged(at))
            {
                at.y = _layout.WaterLevel;
                _underfoot = SurfaceMedium.Water;
            }
            else
            {
                _underfoot = SurfaceMedium.Solid;
            }

            _rotation = Quaternion.LookRotation(heading.normalized, Vector3.up);
            _position = at + Vector3.up * FlyAnatomy.StandHeight;
            NewFooting(Vector3.up);
        }

        private bool Inside(Vector3 point)
        {
            var b = _layout.Interior;
            const float slack = 0.3f;
            return point.x > b.min.x - slack && point.x < b.max.x + slack && point.y > b.min.y - slack && point.y < b.max.y + slack
                   && point.z > b.min.z - slack && point.z < b.max.z + slack;
        }

        private bool Advance(float dt)
        {
            var up = _rotation * Vector3.up;
            _rotation = Quaternion.AngleAxis(_turn * dt, up) * _rotation;
            var forward = _rotation * Vector3.forward;
            var step = forward * (_walkSpeed * dt);
            var reach = FlyAnatomy.StandHeight;

            // Something upright ahead (a stone, a stem, the glass): step onto it.
            if (_walkSpeed > 0f && _surface.Cast(_position - up * (reach * 0.4f), forward, 1.4f + step.magnitude, false, out var wall)
                && Vector3.Dot(wall.Normal, up) < 0.6f)
            {
                var along = Vector3.ProjectOnPlane(up, wall.Normal);
                if (along.sqrMagnitude < 1e-4f) along = Vector3.ProjectOnPlane(forward, wall.Normal);
                _rotation = Quaternion.LookRotation(along.normalized, wall.Normal);
                _position = wall.Point + wall.Normal * reach;
                _underfoot = wall.Medium;
                NewFooting(wall.Normal);
                return true;
            }

            var over = _position + step;
            if (_surface.Cast(over + up * 0.5f, -up, reach + 1.6f, true, out var ground))
            {
                if (!AlongThinFooting(ground, forward, step.magnitude, reach)) StandOn(ground, up, reach, dt);
                return true;
            }

            // Past an edge: the surface continues round the corner, under where the fly was heading.
            var under = over + forward * 0.4f - up * (reach + 0.6f);
            if (_surface.Cast(under, -forward, 1.8f, false, out var side))
            {
                _rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(-up, side.Normal).normalized, side.Normal);
                _position = side.Point + side.Normal * reach;
                _underfoot = side.Medium;
                NewFooting(side.Normal);
                return true;
            }

            // The edge of a blade or the rim of a leaf passes beside the middle of the body: the feet have hold of it.
            if (_surface.Sweep(over + up * 0.3f, over - up * reach, StanceRadius, out _, out var hold))
            {
                if (!AlongThinFooting(hold, forward, step.magnitude, reach)) StandOn(hold, up, reach, dt);
                return true;
            }

            Fall();
            return false;
        }

        private void StandOn(SurfaceContact footing, Vector3 up, float reach, float dt)
        {
            var targetUp = Vector3.Slerp(up, footing.Normal, 1f - Mathf.Exp(-dt / 0.06f)).normalized;
            _rotation = Quaternion.FromToRotation(up, targetUp) * _rotation;
            _position = footing.Point + targetUp * reach;
            _underfoot = footing.Medium;
        }

        private void NewFooting(Vector3 normal)
        {
            _footingNormal = normal;
            _footingRotation = Vector3.zero;
        }

        // Walking round a grass blade would take the fly in circles on the spot. Its legs span more than the blade is
        // wide, so it turns to walk along it: the way it was already heading, or upward when it was heading across,
        // as flies climb.
        private bool AlongThinFooting(SurfaceContact ground, Vector3 forward, float walked, float reach)
        {
            var axis = Vector3.Cross(_footingNormal, ground.Normal);
            var turned = Vector3.Angle(_footingNormal, ground.Normal);
            _footingNormal = ground.Normal;
            // Turns add up only when they go the same way round. Over a grain or a pebble the footing tilts forth and
            // back about opposite axes, and cancels.
            _footingRotation *= Mathf.Exp(-walked / ThinFootingLength);
            if (axis.sqrMagnitude > 1e-10f) _footingRotation += axis.normalized * turned;
            if (_footingRotation.magnitude < ThinFootingTurn) return false;
            axis = _footingRotation.normalized;
            var heading = Vector3.Dot(forward, axis);
            if (Mathf.Abs(heading) < 0.2f) heading = axis.y;
            if (heading < 0f) axis = -axis;
            var along = Vector3.ProjectOnPlane(axis, ground.Normal);
            if (along.sqrMagnitude < 1e-6f) return false;
            _rotation = Quaternion.LookRotation(along.normalized, ground.Normal);
            _position = ground.Point + ground.Normal * reach;
            _underfoot = ground.Medium;
            _footingRotation = Vector3.zero;
            return true;
        }

        // Tripod gait. A foot on the ground stays where it was put; the body travels over it.
        private void StepLegs(float dt)
        {
            var pivoting = Mathf.Abs(_walkSpeed) < 2f;
            var frequency = Mathf.Max(Mathf.Abs(_walkSpeed) / StrideLength, pivoting ? Mathf.Abs(_turn) / 30f : 0f);
            frequency = Mathf.Clamp(frequency, 3f, 16f);
            _gaitPhase = (_gaitPhase + frequency * dt) % 1f;
            var up = _rotation * Vector3.up;
            var velocity = _rotation * Vector3.forward * _walkSpeed;
            var spin = up * (_turn * Mathf.Deg2Rad);
            var lead = (1f - SwingFraction) / frequency * 0.5f;
            for (var leg = 0; leg < 6; leg++)
            {
                var phase = (_gaitPhase + FlyAnatomy.GaitOffset(leg)) % 1f;
                var swinging = phase < SwingFraction;
                var rest = _position + _rotation * FlyAnatomy.FootRest(leg);
                if (swinging && !_swing[leg])
                {
                    _swingFrom[leg] = _feet[leg];
                    var ahead = rest + (velocity + Vector3.Cross(spin, rest - _position)) * (lead + SwingFraction / frequency);
                    _swingTo[leg] = Foothold(leg, ahead, up);
                }

                if (swinging)
                {
                    var t = phase / SwingFraction;
                    _feet[leg] = Vector3.Lerp(_swingFrom[leg], _swingTo[leg], Mathf.SmoothStep(0f, 1f, t)) + up * (Mathf.Sin(t * Mathf.PI) * 0.28f);
                }
                else if (_swing[leg])
                {
                    _feet[leg] = _swingTo[leg];
                }

                _swing[leg] = swinging;
                // A foot left far behind (a sudden turn, a climb onto a stone) is put down again rather than dragged.
                if (!swinging && (_feet[leg] - rest).sqrMagnitude > 1.7f * 1.7f) _feet[leg] = Foothold(leg, rest, up);
            }
        }

        // Standing: feet drift to their resting places without the body moving.
        private void PlantLegs(float dt)
        {
            var up = _rotation * Vector3.up;
            for (var leg = 0; leg < 6; leg++)
            {
                _swing[leg] = false;
                var rest = Foothold(leg, _position + _rotation * FlyAnatomy.FootRest(leg), up);
                if ((_feet[leg] - rest).sqrMagnitude > 0.45f * 0.45f) _feet[leg] = Vector3.MoveTowards(_feet[leg], rest, dt * 8f);
            }
        }

        // Where a foot comes down: on the surface at its place or, when that is past the edge of a leaf or a blade, on the
        // nearest part of it toward the body, as a fly clasps a stem. With nothing in reach the leg is drawn up.
        private Vector3 Foothold(int leg, Vector3 place, Vector3 up)
        {
            const int tries = 6;
            var hip = _position + _rotation * FlyAnatomy.Hip(leg);
            var reach = FlyAnatomy.Reach(leg);
            var under = _position - up * FlyAnatomy.StandHeight;
            for (var i = 0; i < tries; i++)
            {
                var at = Vector3.Lerp(place, under, (float)i / tries);
                if (_surface.Cast(at + up * 0.9f, -up, 2.4f, true, out var contact) && (contact.Point - hip).sqrMagnitude < reach * reach) return contact.Point;
            }

            return Vector3.Lerp(place, hip, 0.4f);
        }

        private void Settle()
        {
            if (_surface.Cast(_position + Vector3.up * 2f, Vector3.down, 40f, true, out var ground))
            {
                _rotation = Quaternion.FromToRotation(Vector3.up, ground.Normal) * _rotation;
                _position = ground.Point + ground.Normal * FlyAnatomy.StandHeight;
                _underfoot = ground.Medium;
            }

            var up = _rotation * Vector3.up;
            for (var leg = 0; leg < 6; leg++) _feet[leg] = Foothold(leg, _position + _rotation * FlyAnatomy.FootRest(leg), up);
        }

        // The jump: the middle legs throw the fly off the surface and the wings start (Card & Dickinson 2008).
        private void TakeOff(bool escape)
        {
            _falling = false;
            _state = FlyState.Flying;
            Behaviour = escape ? "Escape take-off" : "Flying";
            _velocity = _rotation * Vector3.up * 260f + _rotation * Vector3.forward * (escape ? 140f : 60f);
            _airTime = 0f;
            _walkSpeed = 0f;
            _turn = 0f;
            _stepping = false;
            _feeding = false;
            _grooming = false;
            Proboscis = 0f;
            _bow = 0f;
            Grooming = 0f;
        }

        // The footing is gone (the thing it stood on was taken away, or ended) and no wing beat was ordered: the fly
        // falls under gravity, carrying the velocity it was walking with.
        private void Fall()
        {
            _falling = true;
            _state = FlyState.Flying;
            Behaviour = "Falling";
            _velocity = _rotation * Vector3.forward * _walkSpeed;
            _airTime = 0f;
            _walkSpeed = 0f;
            _turn = 0f;
            _stepping = false;
            _feeding = false;
            _grooming = false;
            Proboscis = 0f;
            _bow = 0f;
            Grooming = 0f;
        }

        // Flight carries the fly forward, level, turning with the same steering command as walking, until its legs
        // meet something to land on.
        private void Fly(float dt)
        {
            _airTime += dt;
            var forward = Vector3.ProjectOnPlane(_rotation * Vector3.forward, Vector3.up);
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.ProjectOnPlane(_rotation * Vector3.up, Vector3.up);
            forward = Quaternion.AngleAxis(_turnDemand * dt, Vector3.up) * forward.normalized;

            // The giant fibre firing in a fall opens the wings.
            if (_falling && _escape > EscapeHz) TakeOff(true);
            if (_falling)
            {
                // Nothing under the feet and no wing beat yet: free fall.
                _velocity += Vector3.down * Gravity * dt;
                Behaviour = "Falling";
            }
            else
            {
                // A hop, not a journey: in a space this small a fly glides down again within a second of the jump.
                var cruise = forward * FlightSpeed + Vector3.down * 50f;
                _velocity = Vector3.Lerp(_velocity, cruise, 1f - Mathf.Exp(-dt / 0.25f));
                Behaviour = _airTime < 0.15f ? Behaviour : "Flying";
            }

            var next = _position + _velocity * dt;
            _speed = _velocity.magnitude;

            if (_surface.Sweep(_position, next, BodyRadius, out _, out var contact))
            {
                // The sweep meets what has a collider; moss on the ground has none and carries the fly all the same.
                var lands = contact.Point;
                if (contact.Normal.y > 0.5f && _surface.Cast(lands + Vector3.up * BodyRadius, Vector3.down, 2f * BodyRadius, false, out var lying)) lands = lying.Point;
                Land(lands, contact.Normal, forward, contact.Medium);
                return;
            }

            if (next.y - FlyAnatomy.StandHeight < _layout.WaterLevel && _layout.IsInPool(next.x, next.z))
            {
                Land(new Vector3(next.x, _layout.WaterLevel, next.z), Vector3.up, forward, SurfaceMedium.Water);
                return;
            }

            var soil = _surface.Ground(next, 0f);
            if (next.y - BodyRadius < soil)
            {
                Land(new Vector3(next.x, soil, next.z), Vector3.up, forward, SurfaceMedium.Solid);
                return;
            }

            var interior = _layout.Interior;
            if (!interior.Contains(next))
            {
                // The open top of the tank is covered: treat the cover as the surface it is.
                var clamped = interior.ClosestPoint(next);
                var normal = (interior.center - clamped).normalized;
                Land(clamped, Mathf.Abs(next.y - clamped.y) > 0.01f ? Vector3.down : normal, forward, SurfaceMedium.Solid);
                return;
            }

            _position = next;
            // A falling fly rights itself more slowly than a flying one steers.
            _rotation = Quaternion.Slerp(_rotation, Quaternion.LookRotation(forward + Vector3.up * (_falling ? 0f : 0.15f), Vector3.up), 1f - Mathf.Exp(-dt / (_falling ? 0.3f : 0.08f)));
            for (var leg = 0; leg < 6; leg++) _feet[leg] = _position + _rotation * (FlyAnatomy.FootRest(leg) * 0.55f + new Vector3(0f, 0.2f, -0.15f));
        }

        private void Land(Vector3 point, Vector3 normal, Vector3 forward, SurfaceMedium medium)
        {
            _falling = false;
            var along = Vector3.ProjectOnPlane(forward, normal);
            if (along.sqrMagnitude < 1e-4f) along = Vector3.ProjectOnPlane(Vector3.up, normal);
            _rotation = Quaternion.LookRotation(along.normalized, normal);
            _position = point + normal * FlyAnatomy.StandHeight;
            _velocity = Vector3.zero;
            _underfoot = medium;
            NewFooting(normal);
            ForgetView();
            _state = FlyState.Standing;
            Behaviour = "Standing";
            _speed = 0f;
            for (var leg = 0; leg < 6; leg++)
            {
                _swing[leg] = false;
                _feet[leg] = Foothold(leg, _position + _rotation * FlyAnatomy.FootRest(leg), normal);
            }
        }
    }
}
