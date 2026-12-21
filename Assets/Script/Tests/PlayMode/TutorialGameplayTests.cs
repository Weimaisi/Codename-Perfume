using System.Collections;
using NUnit.Framework;
using Perfume.Core;
using Perfume.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace Perfume.Tests
{
    public sealed class TutorialGameplayTests
    {
        private TutorialGameController controller;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Gameplay.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("Gameplay", LoadSceneMode.Single);
#endif
            yield return null;
            controller = GameObject.Find("TutorialGameplay").GetComponent<TutorialGameController>();
            Assert.That(controller.IsInitialized, Is.True);
        }

        [UnityTest]
        public IEnumerator SceneInitializesExactlyOneLayoutAtConfiguredStart()
        {
            Assert.That(controller.State.Position, Is.EqualTo(new GridPosition(0, 1)));
            Assert.That(controller.State.StepCount, Is.Zero);
            Assert.That(controller.GetComponentsInChildren<Presentation.LevelLayoutView>(true).Length, Is.EqualTo(1));
            Assert.That(controller.Layout.Player.transform.position,
                Is.EqualTo(controller.Layout.GetCell(controller.State.Position).PlayerAnchor.position));
            Assert.That(controller.GetComponent<TutorialKeyboardInput>(), Is.Not.Null);
            Assert.That(controller.GetComponent<TutorialHud>(), Is.Not.Null);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TutorialCanCollectStarWinUndoAndReplay()
        {
            foreach (Direction direction in new[] { Direction.Down, Direction.Right, Direction.Down,
                Direction.Left, Direction.Left, Direction.Down, Direction.Right })
            {
                controller.Move(direction);
                yield return null;
            }
            Assert.That(controller.Won, Is.True);
            Assert.That(controller.StepCount, Is.EqualTo(7));
            Assert.That(controller.CollectedStarCount, Is.EqualTo(1));
            Assert.That(controller.State.Ink.Mask, Is.EqualTo(ColorMask.Orange));
            controller.Undo();
            Assert.That(controller.Won, Is.False);
            Assert.That(controller.StepCount, Is.EqualTo(6));
            controller.Move(Direction.Right);
            Assert.That(controller.Won, Is.True);
        }

        [UnityTest]
        public IEnumerator InvalidMovesUndoAndResetKeepViewAndStateConsistent()
        {
            LevelState initial = controller.State;
            controller.Move(Direction.Left);
            Assert.That(controller.State, Is.SameAs(initial));
            controller.Move(Direction.Down);
            Assert.That(controller.State.Ink.Yellow, Is.EqualTo(7));
            controller.Undo();
            Assert.That(controller.State, Is.SameAs(initial));
            controller.Move(Direction.Down);
            controller.ResetLevel();
            Assert.That(controller.StepCount, Is.Zero);
            Assert.That(controller.CanUndo, Is.False);
            Assert.That(controller.CollectedStarCount, Is.Zero);
            Assert.That(controller.State.Ink.Mask, Is.EqualTo(ColorMask.None));
            Assert.That(controller.Layout.Player.transform.position,
                Is.EqualTo(controller.Layout.GetCell(controller.State.Position).PlayerAnchor.position));
            yield return null;
        }

        [UnityTest]
        public IEnumerator DisableEnableRestoresPresentationWithoutDuplicatingSession()
        {
            controller.Move(Direction.Down);
            LevelState before = controller.State;
            controller.enabled = false;
            Assert.That(controller.CanInteract, Is.False);
            Assert.That(controller.Layout.gameObject.activeSelf, Is.False);
            controller.Move(Direction.Down);
            Assert.That(controller.State, Is.SameAs(before));
            controller.enabled = true;
            Assert.That(controller.State, Is.SameAs(before));
            Assert.That(controller.Layout.gameObject.activeSelf, Is.True);
            Assert.That(controller.GetComponentsInChildren<Presentation.LevelLayoutView>(true).Length, Is.EqualTo(1));
            yield return null;
        }
    }
}
