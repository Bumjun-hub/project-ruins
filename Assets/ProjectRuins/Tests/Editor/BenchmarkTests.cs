using System.Collections;
using NUnit.Framework;
using ProjectRuins.Editor;
using ProjectRuins.WorldGeneration;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectRuins.Tests
{
    public sealed class BenchmarkTests
    {
        [UnityTest, Explicit("Run separately with the graphics device enabled.")]
        public IEnumerator ProfileIntersection()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            var eye = Camera.main;
            var target = new RenderTexture(1920, 1080, 24);
            eye.targetTexture = target;
            try
            {
                yield return IntersectionBenchmark.Run(Object.FindAnyObjectByType<IntersectionWorld>(), eye);
            }
            finally
            {
                eye.targetTexture = null;
                Object.Destroy(target);
            }
            yield return new ExitPlayMode();
        }
    }
}
