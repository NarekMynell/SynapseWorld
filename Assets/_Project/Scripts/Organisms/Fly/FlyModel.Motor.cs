using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Core;
using UnityEngine;

namespace SynapseWorld.Organisms.Fly
{
    internal sealed partial class FlyModel
    {
        private const float ArousalSeconds = 6f;
        private const float SwingFraction = 0.42f;
        private const float StrideLength = 0.9f;

        private int[] _forwardDn, _backwardDn, _turnLeftDn, _turnRightDn, _giantFibre, _loomingDn, _groomingDn, _proboscisMn;
        private float _forwardRate, _backwardRate, _turnRate, _escapeRate, _groomRate, _feedRate;
        private float _heading;
        private float _altitude;
        private float _landAfter;

        private void SetUpMotor(IConnectome c)
        {
            _forwardDn = Concat(CellGroups.OrEmpty(c, "dn.DNp09.L"), CellGroups.OrEmpty(c, "dn.DNp09.R"), CellGroups.OrEmpty(c, "dn.DNg100.L"), CellGroups.OrEmpty(c, "dn.DNg100.R"));
            _backwardDn = Concat(CellGroups.OrEmpty(c, "dn.MDN.L"), CellGroups.OrEmpty(c, "dn.MDN.R"));
            _turnLeftDn = Concat(CellGroups.OrEmpty(c, "dn.DNa02.L"), CellGroups.OrEmpty(c, "dn.DNa01.L"), CellGroups.OrEmpty(c, "dn.DNg13.R"));
            _turnRightDn = Concat(CellGroups.OrEmpty(c, "dn.DNa02.R"), CellGroups.OrEmpty(c, "dn.DNa01.R"), CellGroups.OrEmpty(c, "dn.DNg13.L"));
            _giantFibre = Concat(CellGroups.OrEmpty(c, "dn.DNp01.L"), CellGroups.OrEmpty(c, "dn.DNp01.R"));
            _loomingDn = Concat(CellGroups.OrEmpty(c, "dn.DNp02.L"), CellGroups.OrEmpty(c, "dn.DNp02.R"), CellGroups.OrEmpty(c, "dn.DNp04.L"), CellGroups.OrEmpty(c, "dn.DNp04.R"), CellGroups.OrEmpty(c, "dn.DNp11.L"), CellGroups.OrEmpty(c, "dn.DNp11.R"));
            _groomingDn = CellGroups.OrEmpty(c, "dn.antennalGrooming");
            _proboscisMn = CellGroups.OrEmpty(c, "motor.MN9");

            _channels.Add(new NeuralChannel("Forward DNs", "DNp09, DNg100 (BDN2)", NeuralChannelKind.Motor, _forwardDn));
            _channels.Add(new NeuralChannel("Moonwalker DNs", "MDN, backward walking", NeuralChannelKind.Motor, _backwardDn));
            _channels.Add(new NeuralChannel("Steering DNs left", "DNa01, DNa02 L", NeuralChannelKind.Motor, _turnLeftDn));
            _channels.Add(new NeuralChannel("Steering DNs right", "DNa01, DNa02 R", NeuralChannelKind.Motor, _turnRightDn));
            _channels.Add(new NeuralChannel("Giant fibre", "DNp01, escape take-off", NeuralChannelKind.Motor, _giantFibre));
            _channels.Add(new NeuralChannel("Antennal grooming DNs", "aDN", NeuralChannelKind.Motor, _groomingDn));
            _channels.Add(new NeuralChannel("MN9", "proboscis extension", NeuralChannelKind.Motor, _proboscisMn));
            _heading = _rotation.eulerAngles.y;
        }

        private void ReadDescendingDrive(float dt)
        {
            _forwardRate = CellGroups.MeanOutput(_network, _forwardDn);
            _backwardRate = CellGroups.MeanOutput(_network, _backwardDn);
            _turnRate = CellGroups.MeanOutput(_network, _turnLeftDn) - CellGroups.MeanOutput(_network, _turnRightDn);
            _escapeRate = Mathf.Max(CellGroups.MeanOutput(_network, _giantFibre) * 4f, CellGroups.MeanOutput(_network, _loomingDn));
            _groomRate = CellGroups.MeanOutput(_network, _groomingDn);
            _feedRate = CellGroups.MeanOutput(_network, _proboscisMn);

            // Nerve-cord arousal: an Ornstein-Uhlenbeck process biased by forward descending drive.
            var noise = (float)(_random.NextDouble() * 2.0 - 1.0) * Mathf.Sqrt(dt / ArousalSeconds) * 1.6f;
            _arousal += (-(_arousal - 0.35f) / ArousalSeconds + _forwardRate * 0.02f) * dt + noise;
            _arousal = Mathf.Clamp(_arousal, -1f, 2f);
        }

        private void Walk(float dt)
        {
            var feeding = _feedRate > 12f;
            Proboscis = Mathf.MoveTowards(Proboscis, feeding ? 1f : 0f, dt * 6f);

            if (_escapeRate > 25f || _bristleTouch > 0.75f)
            {
                TakeOff();
                return;
            }

            if (_groomRate > 15f && _state != FlyState.Grooming) SetState(FlyState.Grooming);
            if (_state == FlyState.Grooming)
            {
                Behaviour = "Grooming antennae";
                _speed = 0f;
                if (_groomRate < 6f && _stateTime > 1.5f) SetState(FlyState.Standing);
                FollowSurface(dt, 0f);
                return;
            }

            if (feeding)
            {
                SetState(FlyState.Feeding);
                Behaviour = _groundTaste[0] > 5f ? "Feeding, proboscis extended" : "Proboscis extended";
                if (_groundTaste[0] > 5f && _items.TryFind(_position, 1.5f, out var food)) food.Consume(dt * 0.0005f);
                _speed = 0f;
                FollowSurface(dt, 0f);
                return;
            }

            var backward = Mathf.Clamp01(_backwardRate / 15f);
            var drive = Mathf.Clamp01(_arousal + _forwardRate / 20f);
            _walkDrive = Mathf.MoveTowards(_walkDrive, backward > 0.2f ? -backward : drive > 0.45f ? drive : 0f, dt * 3f);
            var turnNoise = (float)(_random.NextDouble() * 2.0 - 1.0) * 1.4f;
            var turn = Mathf.Clamp(_turnRate / 10f, -1f, 1f) + turnNoise * Mathf.Abs(_walkDrive);
            _turn = Mathf.Lerp(_turn, turn, 1f - Mathf.Exp(-dt / 0.25f));

            if (Mathf.Abs(_walkDrive) < 0.05f)
            {
                SetState(FlyState.Standing);
                Behaviour = "Standing";
                _speed = Mathf.MoveTowards(_speed, 0f, dt * 40f);
            }
            else
            {
                SetState(FlyState.Walking);
                Behaviour = _walkDrive < 0f ? "Walking backward" : Mathf.Abs(_turn) > 0.6f ? "Turning" : "Walking";
                _speed = WalkSpeedMax * Mathf.Abs(_walkDrive);
            }

            FollowSurface(dt, _speed * Mathf.Sign(_walkDrive));
            StepLegs(dt);
        }

        private void FollowSurface(float dt, float speed)
        {
            var up = _rotation * Vector3.up;
            _rotation = Quaternion.AngleAxis(_turn * TurnRateMax * Mathf.Rad2Deg * dt, up) * _rotation;
            var forward = _rotation * Vector3.forward;
            var step = forward * speed * dt;

            // Climb onto a surface ahead (stone, glass, food): the fly re-orients its body to the new surface.
            if (speed > 0f && Physics.Raycast(_position, forward, out var wall, 0.9f + step.magnitude, _surfaceMask, QueryTriggerInteraction.Ignore))
            {
                _rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(forward, wall.normal).normalized + wall.normal * 0.01f, wall.normal);
                up = wall.normal;
            }

            var probe = _position + step + up * 1.2f;
            if (Physics.Raycast(probe, -up, out var ground, 3f, _surfaceMask, QueryTriggerInteraction.Ignore))
            {
                var targetUp = Vector3.Slerp(up, ground.normal, 1f - Mathf.Exp(-dt / 0.05f));
                _rotation = Quaternion.FromToRotation(up, targetUp) * _rotation;
                _position = ground.point + targetUp * StandHeight;
            }
            else
            {
                // Over an edge with nothing underfoot: drop off and fly.
                TakeOff();
                return;
            }

            var floor = _layout.GroundHeight(_position.x, _position.z);
            if (_position.y < floor + StandHeight * 0.5f)
            {
                _position = new Vector3(_position.x, floor + StandHeight, _position.z);
                _rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(_rotation * Vector3.forward, Vector3.up).normalized + new Vector3(0f, 0f, 1e-4f), Vector3.up);
            }

            KeepInsideTank();
        }

        private void StepLegs(float dt)
        {
            var frequency = 4f + 9f * Mathf.Abs(_walkDrive);
            _gaitPhase = (_gaitPhase + frequency * dt) % 1f;
            var up = _rotation * Vector3.up;
            var direction = Mathf.Sign(_walkDrive);
            for (var leg = 0; leg < 6; leg++)
            {
                var phase = (_gaitPhase + FlyAnatomy.GaitOffset(leg)) % 1f;
                var swinging = phase < SwingFraction;
                var rest = _position + _rotation * FlyAnatomy.FootRest(leg, StandHeight);
                var target = rest + _rotation * Vector3.forward * (StrideLength * 0.5f * direction);
                if (swinging && !_swing[leg]) _swingFrom[leg] = _feet[leg];
                if (swinging)
                {
                    var t = phase / SwingFraction;
                    _feet[leg] = Vector3.Lerp(_swingFrom[leg], target, t) + up * (Mathf.Sin(t * Mathf.PI) * 0.25f);
                }
                else if (_swing[leg])
                {
                    _feet[leg] = target;
                }

                _swing[leg] = swinging;
                if ((_feet[leg] - rest).sqrMagnitude > 2.5f) _feet[leg] = rest;
            }
        }

        private void TakeOff()
        {
            SetState(FlyState.Flying);
            Behaviour = _escapeRate > 25f ? "Escape take-off" : "Flying";
            _velocity = (_rotation * Vector3.up) * 60f + (_rotation * Vector3.forward) * 40f;
            _heading = Quaternion.LookRotation(Vector3.ProjectOnPlane(_rotation * Vector3.forward, Vector3.up).normalized + new Vector3(0f, 0f, 1e-4f)).eulerAngles.y;
            _altitude = 15f + (float)_random.NextDouble() * 30f;
            _landAfter = 2f + (float)_random.NextDouble() * 5f;
            _flightTime = 0f;
            Proboscis = 0f;
        }

        private void Fly(float dt)
        {
            _flightTime += dt;
            var bounds = _layout.Interior;
            var forward = Quaternion.Euler(0f, _heading, 0f) * Vector3.forward;
            var steering = Mathf.Clamp(_turnRate / 8f, -1f, 1f) + (float)(_random.NextDouble() * 2.0 - 1.0) * 0.8f;
            if (Physics.Raycast(_position, forward, 30f, _surfaceMask, QueryTriggerInteraction.Ignore) || !bounds.Contains(_position + forward * 25f)) steering = 2.5f;
            _heading += steering * 140f * dt;
            forward = Quaternion.Euler(0f, _heading, 0f) * Vector3.forward;

            var ground = _layout.GroundHeight(_position.x, _position.z);
            var landing = _flightTime > _landAfter;
            var targetHeight = landing ? ground : ground + _altitude;
            var desired = forward * FlightSpeed * (landing ? 0.35f : 1f) + Vector3.up * Mathf.Clamp((targetHeight - _position.y) * 2.5f, -60f, 60f);
            _velocity = Vector3.Lerp(_velocity, desired, 1f - Mathf.Exp(-dt / 0.15f));
            _position += _velocity * dt;
            var bodyForward = Vector3.Normalize(_velocity + forward * 5f);
            _rotation = Quaternion.LookRotation(bodyForward, Vector3.up);
            _speed = _velocity.magnitude;
            Behaviour = landing ? "Landing" : "Flying";
            KeepInsideTank();

            if (landing && Physics.Raycast(_position + Vector3.up, Vector3.down, out var hit, 2f + StandHeight, _surfaceMask, QueryTriggerInteraction.Ignore))
            {
                _position = hit.point + hit.normal * StandHeight;
                _rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(forward, hit.normal).normalized, hit.normal);
                _velocity = Vector3.zero;
                SetState(FlyState.Standing);
                for (var leg = 0; leg < 6; leg++) _feet[leg] = _position + _rotation * FlyAnatomy.FootRest(leg, StandHeight);
            }
            else
            {
                for (var leg = 0; leg < 6; leg++) _feet[leg] = _position + _rotation * (FlyAnatomy.FootRest(leg, StandHeight) * 0.6f + new Vector3(0f, 0.15f, -0.2f));
            }
        }

        private void KeepInsideTank()
        {
            var b = _layout.Interior;
            var margin = 0.6f;
            _position = new Vector3(
                Mathf.Clamp(_position.x, b.min.x + margin, b.max.x - margin),
                Mathf.Clamp(_position.y, b.min.y + margin, b.max.y - margin),
                Mathf.Clamp(_position.z, b.min.z + margin, b.max.z - margin));
        }
    }
}
