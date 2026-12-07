using System;
using System.Collections.Generic;
using AlgoXR.Algorithms;
using UnityEngine;

namespace AlgoXR.Core
{
    /// <summary>
    /// Plays algorithm steps: Play / Pause / Step Forward / Step Back / Reset / Speed.
    /// Supports several "lanes" advancing in lock-step — lane 0 is the main algorithm,
    /// lane 1 is the second grid in compare mode (e.g. DDA vs Bresenham).
    /// </summary>
    public sealed class AlgorithmPlayer : MonoBehaviour
    {
        private sealed class Lane
        {
            public StepCursor cursor;
            public IStepSink sink;
            public IGraphicsAlgorithm algorithm;
        }

        [SerializeField] private AppConfig config;

        private readonly List<Lane> _lanes = new List<Lane>();
        private float _accumulator;

        /// <summary>Raised whenever the visible step changes.</summary>
        public event Action StepChanged;
        /// <summary>Raised when Play/Pause state changes.</summary>
        public event Action<bool> PlayingChanged;

        public bool IsPlaying { get; private set; }
        public float StepsPerSecond { get; private set; } = 3f;
        public int LaneCount => _lanes.Count;
        public bool HasRun => _lanes.Count > 0;

        public void SetConfig(AppConfig appConfig)
        {
            config = appConfig;
            StepsPerSecond = config.defaultStepsPerSecond;
        }

        private void Awake()
        {
            if (config != null)
            {
                StepsPerSecond = config.defaultStepsPerSecond;
            }
        }

        /// <summary>Removes all lanes and clears their grids.</summary>
        public void Clear()
        {
            SetPlaying(false);
            foreach (Lane lane in _lanes)
            {
                lane.sink.ClearSteps();
            }
            _lanes.Clear();
            StepChanged?.Invoke();
        }

        /// <summary>Adds an algorithm run rendered to <paramref name="sink"/>.</summary>
        public void AddLane(IGraphicsAlgorithm algorithm, AlgorithmInput input, IStepSink sink)
        {
            int cap = config != null ? config.maxCachedSteps : 20000;
            var lane = new Lane { algorithm = algorithm, sink = sink, cursor = new StepCursor(algorithm.Run(input), cap) };
            _lanes.Add(lane);
            sink.Present(lane.cursor.Steps, lane.cursor.Index);
        }

        public AlgorithmStep CurrentStep(int lane = 0) => lane < _lanes.Count ? _lanes[lane].cursor.Current : null;
        public int CurrentIndex(int lane = 0) => lane < _lanes.Count ? _lanes[lane].cursor.Index : -1;
        public int KnownTotal(int lane = 0) => lane < _lanes.Count ? _lanes[lane].cursor.KnownTotal : -1;
        public IGraphicsAlgorithm Algorithm(int lane = 0) => lane < _lanes.Count ? _lanes[lane].algorithm : null;

        public bool IsAtEnd
        {
            get
            {
                foreach (Lane lane in _lanes)
                {
                    if (!lane.cursor.IsAtEnd) return false;
                }
                return true;
            }
        }

        public void Play()
        {
            if (!HasRun) return;
            if (IsAtEnd) ResetSteps();
            SetPlaying(true);
        }

        public void Pause() => SetPlaying(false);

        public void TogglePlay()
        {
            if (IsPlaying) Pause(); else Play();
        }

        /// <summary>Advances every lane by one step. Returns false when all are finished.</summary>
        public bool StepForward()
        {
            bool advanced = false;
            foreach (Lane lane in _lanes)
            {
                if (lane.cursor.TryMoveNext())
                {
                    advanced = true;
                    lane.sink.Present(lane.cursor.Steps, lane.cursor.Index);
                }
            }
            // Also notify when nothing advanced: the cursors now know the total step count.
            StepChanged?.Invoke();
            return advanced;
        }

        public void StepBack()
        {
            SetPlaying(false);
            bool moved = false;
            foreach (Lane lane in _lanes)
            {
                if (lane.cursor.TryMovePrevious())
                {
                    moved = true;
                    lane.sink.Present(lane.cursor.Steps, lane.cursor.Index);
                }
            }
            if (moved)
            {
                StepChanged?.Invoke();
            }
        }

        public void ResetSteps()
        {
            SetPlaying(false);
            foreach (Lane lane in _lanes)
            {
                lane.cursor.Rewind();
                lane.sink.Present(lane.cursor.Steps, lane.cursor.Index);
            }
            StepChanged?.Invoke();
        }

        public void SetSpeed(float stepsPerSecond)
        {
            float min = config != null ? config.minStepsPerSecond : 0.5f;
            float max = config != null ? config.maxStepsPerSecond : 30f;
            StepsPerSecond = Mathf.Clamp(stepsPerSecond, min, max);
        }

        private void SetPlaying(bool playing)
        {
            if (IsPlaying == playing) return;
            IsPlaying = playing;
            _accumulator = 0f;
            PlayingChanged?.Invoke(playing);
        }

        private void Update()
        {
            if (!IsPlaying) return;

            // Fixed-rate stepping independent of frame rate: accumulate time and take as
            // many whole steps as have elapsed (several per frame at high speeds).
            _accumulator += Time.deltaTime * StepsPerSecond;
            while (_accumulator >= 1f)
            {
                _accumulator -= 1f;
                if (!StepForward())
                {
                    SetPlaying(false);
                    break;
                }
            }
        }
    }
}
