using System;
using System.Collections;
using System.Linq;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private SelectionManager selectionManager;
    [SerializeField] private BoardGrid grid;
    [SerializeField] private AnimationCurve bounceAnimation;
    [SerializeField] private DiceManager diceManager;
    [SerializeField] private GameObject targetCursor;

    [Header("Target cursor selection colours")]
    [SerializeField] private Color goodSelection;
    [SerializeField] private Color badSelection;

    [Header("Dice roll colours")]
    [SerializeField] private Color redColour;
    [SerializeField] private Color blueColour;

    private Player currentPlayer;
    private GameState gameState;
    private int dancerMoveCount;
    private Transform currentBlock;
    private float dancerHeightOffGround = 0.02f;

    private Color CurrentPlayerColour => currentPlayer == Player.Blue ? blueColour : redColour;

    IEnumerator Start()
    {
        diceManager.DiceRolled += Dice_Rolled;
        selectionManager.BlockSelected += SelectionManager_BlockSelected;
        gameState = GameState.PlaceDancers;
        currentPlayer = Player.Blue;
        dancerMoveCount = 4;
        selectionManager.IsSelectionValid = IsSelectionValid;

        while (!grid.Ready)
        {
            yield return null;
        }

        gameState = GameState.FirstMove;
        diceManager.ShowRollButton(CurrentPlayerColour);
    }

    private SelectionMode IsSelectionValid(Transform t)
    {
        if (GameStateDisallowsSelection() || (gameState == GameState.FirstMove && t.name != "Square 9"))
        {
            targetCursor.SetActive(false);
            return SelectionMode.Invalid;
        }

        var found = t.Find(currentPlayer.ToString()) != null;
        currentBlock = found ? t : null;

        if (currentBlock != null)
        {
            var index = currentBlock.BlockIndex();
            var newSquareName = $"Square {index + diceManager.LastRoll}";
            var targetBlock = grid.Blocks.FirstOrDefault(block => block.name == newSquareName);

            targetCursor.transform.localPosition = Vector3.zero;
            targetCursor.transform.position = targetBlock.transform.position + Vector3.up * 0.2f;
            targetCursor.transform.SetParent(transform);
            targetCursor.SetActive(found);
            
            if (IsValidMove(currentBlock, targetBlock))
            {
                targetCursor.GetComponentInChildren<MeshRenderer>().material.color = goodSelection;
            }
            else
            {
                targetCursor.GetComponentInChildren<MeshRenderer>().material.color = badSelection;
                return SelectionMode.CursorVisible;
            }
        }

        return found ? SelectionMode.Valid : SelectionMode.Invalid;
    }

    private bool IsValidMove(Transform start, Transform end)
    {
        // Start and end positions can't be the same dancer
        var dancerName = currentPlayer.ToString();
        if (start.HasDancer(dancerName) && end.HasDancer(dancerName)) return false;

        // Can't jump over two dancers of the same colour
        var oppositeDancer = currentPlayer == Player.Blue ? "Red" : "Blue";
        var sIndex = start.BlockIndex();
        var eIndex = end.BlockIndex() + 1;

        var lastDancerIsOpposite = false;
        for (int i = sIndex + 1; i <= eIndex; i++)
        {
            var hasDancer = grid.Blocks[i].HasDancer(oppositeDancer);
            if (lastDancerIsOpposite && hasDancer)
            {
                return false;
            }

            lastDancerIsOpposite = hasDancer;
        }

        return true;
    }

    private IEnumerator DancerJumpSquare(Vector3 startPos, Vector3 targetPos, Transform dancer)
    {
        var time = 0f;
        while (time < 1f)
        {
            var pos = Vector3.Lerp(startPos, targetPos, time);
            dancer.transform.position = pos + Vector3.up * bounceAnimation.Evaluate(time);
            time += Time.deltaTime / 0.25f;
            yield return null;
        }
    }

    private IEnumerator DancerAnimation(Transform dancer, int blockIndex)
    {
        var newSquareName = $"Square {blockIndex}";
        var targetBlock = grid.Blocks.FirstOrDefault(block => block.name == newSquareName);

        var startPos = dancer.position;
        var targetPos = targetBlock.position + new Vector3(0, dancerHeightOffGround, 0);

        yield return DancerJumpSquare(startPos, targetPos, dancer);

        dancer.position = targetBlock.position + new Vector3(0, dancerHeightOffGround, 0);
        dancer.SetParent(targetBlock);
    }

    private IEnumerator MoveAndSwapDancers(Action postMoveAction)
    {
        gameState = GameState.MoveDancer;
        var index = currentBlock.BlockIndex();
        var dancer = currentBlock.Find(currentPlayer.ToString());
        var startBlock = currentBlock;

        var willSwap = grid.Blocks
                           .FirstOrDefault(block => block.name == $"Square {index + dancerMoveCount}")
                           .IsOccupied(out var otherDancer);

        int targetIndex = index + dancerMoveCount;

        for (int i = index; i < targetIndex; i++)
        {
            yield return DancerAnimation(dancer, i + 1);
        }

        if (willSwap)
        {
            for (int i = index + dancerMoveCount; i >= index; i--)
            {
                yield return DancerAnimation(otherDancer, i);
            }
        }

        selectionManager.ClearSelection();
        postMoveAction?.Invoke();
    }

    private void ChooseNextState()
    {
        gameState = GameState.RollDice;

        if (!LastRollIsDoAgain())
        {
            currentPlayer = currentPlayer == Player.Blue ? Player.Red : Player.Blue;
        }

        // Do we need to do anything else here..?

        // If not, roll the dice!
        if (gameState == GameState.RollDice)
        {
            diceManager.ShowRollButton(CurrentPlayerColour);
        }
    }

    private bool LastRollIsDoAgain() => dancerMoveCount == 1 || dancerMoveCount == 4 || dancerMoveCount == 6;

    private bool GameStateDisallowsSelection() => gameState == GameState.PlaceDancers || gameState == GameState.RollDice;

    private void Dice_Rolled(object sender, EventArgs e)
    {
        dancerMoveCount = diceManager.LastRoll;
        gameState = GameState.SelectDancer;
    }

    private void SelectionManager_BlockSelected(object sender, EventArgs e)
    {
        StartCoroutine(MoveAndSwapDancers(ChooseNextState));
    }
}
