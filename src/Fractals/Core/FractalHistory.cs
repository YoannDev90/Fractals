using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Media.Imaging;

namespace Fractals
{
    /// <summary>
    /// Fractal history management with an on-disk cache
    /// </summary>
    public class FractalHistory
    {
        private readonly List<FractalState> _history = new();
        private readonly object _sync = new();
        private int _currentIndex = -1;
        private readonly string _historyPath;
        private readonly int _maxStates;

        public FractalHistory(string historyPath, int maxStates = 50)
        {
            _historyPath = historyPath;
            _maxStates = maxStates;

            if (!Directory.Exists(_historyPath))
            {
                Directory.CreateDirectory(_historyPath);
            }
        }

        /// <summary>
        /// Adds a state to the history. PNG encoding can be slow, so it runs
        /// outside the lock and the list is then updated quickly.
        /// </summary>
        public void AddState(FractalState state, WriteableBitmap bitmap)
        {
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            var unique = Guid.NewGuid().ToString("N").Substring(0, 8);
            var filename = $"fractal_{timestamp}_{state.ImageWidth}x{state.ImageHeight}_{unique}.png";
            state.ImagePath = Path.Combine(_historyPath, filename);

            using (var fs = File.Open(state.ImagePath, FileMode.Create))
            {
                bitmap.Save(fs, PngBitmapEncoderOptions.Default);
            }

            var filesToDelete = new List<string>();

            lock (_sync)
            {
                // Drop all states after the current index (after undo operations)
                if (_currentIndex < _history.Count - 1)
                {
                    for (int i = _history.Count - 1; i > _currentIndex; i--)
                    {
                        filesToDelete.Add(_history[i].ImagePath);
                        _history.RemoveAt(i);
                    }
                }

                _history.Add(state);
                _currentIndex = _history.Count - 1;

                // Trim the history when it grows too large
                while (_history.Count > _maxStates)
                {
                    filesToDelete.Add(_history[0].ImagePath);
                    _history.RemoveAt(0);
                    _currentIndex--;
                }
            }

            DeleteFiles(filesToDelete);
        }

        /// <summary>
        /// Returns to the previous state (undo)
        /// </summary>
        public FractalState? Undo()
        {
            lock (_sync)
            {
                if (_currentIndex > 0)
                {
                    _currentIndex--;
                    return _history[_currentIndex];
                }
                return null;
            }
        }

        /// <summary>
        /// Advances to the next state (redo)
        /// </summary>
        public FractalState? Redo()
        {
            lock (_sync)
            {
                if (_currentIndex < _history.Count - 1)
                {
                    _currentIndex++;
                    return _history[_currentIndex];
                }
                return null;
            }
        }

        /// <summary>
        /// Loads a state image from disk
        /// </summary>
        public WriteableBitmap? LoadImage(FractalState state)
        {
            byte[]? data;
            lock (_sync)
            {
                if (!File.Exists(state.ImagePath))
                    return null;
                data = File.ReadAllBytes(state.ImagePath);
            }

            using var stream = new MemoryStream(data);
            return WriteableBitmap.Decode(stream);
        }

        private static void DeleteFiles(List<string> paths)
        {
            foreach (var path in paths)
            {
                try
                {
                    if (File.Exists(path))
                        File.Delete(path);
                }
                catch (IOException)
                {
                    // A state being read may still hold a lock on the file.
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }

        public int CurrentIndex
        {
            get { lock (_sync) return _currentIndex; }
        }

        public int Count
        {
            get { lock (_sync) return _history.Count; }
        }

        public bool CanUndo
        {
            get { lock (_sync) return _currentIndex > 0; }
        }

        public bool CanRedo
        {
            get { lock (_sync) return _currentIndex < _history.Count - 1; }
        }
    }
}
