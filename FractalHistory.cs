using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Media.Imaging;

namespace Fractals
{
    /// <summary>
    /// Gestion de l'historique des fractales avec cache disque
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
        /// Ajoute un état à l'historique. L'encodage PNG peut être long : il est
        /// effectué hors du verrou, puis la liste est mise à jour rapidement.
        /// </summary>
        public void AddState(FractalState state, WriteableBitmap bitmap)
        {
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            var unique = Guid.NewGuid().ToString("N").Substring(0, 8);
            var filename = $"fractal_{timestamp}_{state.ImageWidth}x{state.ImageHeight}_{unique}.png";
            state.ImagePath = Path.Combine(_historyPath, filename);

            using (var fs = File.Open(state.ImagePath, FileMode.Create))
            {
                bitmap.Save(fs);
            }

            var filesToDelete = new List<string>();

            lock (_sync)
            {
                // Supprimer tous les états après l'index actuel (si on a fait des undo)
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

                // Nettoyer l'historique si trop d'éléments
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
        /// Revenir à l'état précédent (Undo)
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
        /// Avancer à l'état suivant (Redo)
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
        /// Charge l'image d'un état depuis le disque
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
                    // Un état en cours de lecture peut encore verrouiller le fichier.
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
