using System;
using System.Collections;
using System.Linq;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    private const int HouseOfLifeSquare = 14;
    private const int HouseOfWaterSquare = 26;

    [SerializeField] private SelectionManager selectionManager;
    [SerializeField] private BoardGrid grid;
    [SerializeField] private AnimationCurve bounceAnimation;
    [SerializeField] private DiceManager diceManager;
    [SerializeField] private GameObject targetCursor;
    [SerializeField] private CannotMoveDialog cannotMoveDialog;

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

        cannotMoveDialog.onOkClicked.AddListener(() =>
        {
            cannotMoveDialog.gameObject.SetActive(false);
            gameState = GameState.RollDice;
            currentPlayer = currentPlayer == Player.Blue ? Player.Red : Player.Blue;
        });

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
            var targetIndex = index + diceManager.LastRoll;
            var newSquareName = $"Square {targetIndex}";
            var targetBlock = grid.Blocks.FirstOrDefault(block => block.name == newSquareName);

            // If it's exactly 31 squares, then position it to the right, if it's more, then set it to the current
            // cursor position otherwise set the target cursor position normally.

            var targetCursorPosition = Vector3.zero;
            if (targetIndex >= 30)
            {
                targetCursorPosition = grid.Blocks[29].position + Vector3.right;
            }
            else if (targetBlock)
            {
                targetCursorPosition = targetBlock.transform.position;
            }

            targetCursorPosition += Vector3.up * 0.2f;

            targetCursor.transform.localPosition = Vector3.zero;
            targetCursor.transform.position = targetCursorPosition;
            targetCursor.transform.SetParent(transform);
            targetCursor.SetActive(found);

            if (targetIndex == 30 || IsValidMove(currentBlock, targetBlock))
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
        if (!end)
        {
            // This is the end game -- the player can move onto the next level - Heaven!
            return true;
        }

        // Start and end positions can't be the same dancer
        var dancerName = currentPlayer.ToString();
        if (start.HasDancer(dancerName) && end.HasDancer(dancerName)) return false;

        // Can't jump over two dancers of the same colour
        var oppositeDancer = currentPlayer == Player.Blue ? "Red" : "Blue";
        var sIndex = start.BlockIndex();
        var eIndex = Mathf.Clamp(end.BlockIndex() + 1, 0, grid.Blocks.Count - 1);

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

        // Special Squares
        // • Square 15 is the 'House of Life'.This is a safe square; a piece cannot be swapped off it.
        if (end.HasDancer(oppositeDancer) && end.BlockIndex() == HouseOfLifeSquare)
        {
            return false;
        }

        // • Pieces can leave the board from Squares 26('House of Happiness'}, Square 28 (three ba-birds), Square 29 (two men), and Square 30 ('House of Ra-Horakhty') if the correct number of spaces is thrown.These are all safe squares.
        // NOT GOING TO IMPLEMENT• You must land on Square 26, the 'House of Happiness' in order to progress further. This is a safe square.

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
        var targetPos = Vector3.zero;
        if (!targetBlock)
        {
            targetPos = grid.Blocks[29].transform.position;
        }
        else
        {
            targetPos = targetBlock.transform.position;
        }

        var startPos = dancer.position;
        targetPos += new Vector3(0, dancerHeightOffGround, 0);

        yield return DancerJumpSquare(startPos, targetPos, dancer);

        dancer.position = targetPos + new Vector3(0, dancerHeightOffGround, 0);
        dancer.SetParent(targetBlock);
    }

    private IEnumerator MoveAndSwapDancers(Action postMoveAction)
    {
        gameState = GameState.MoveDancer;
        var index = currentBlock.BlockIndex();
        var dancer = currentBlock.Find(currentPlayer.ToString());
        var startBlock = currentBlock;

        Transform otherDancer = null;
        var willSwap = index + dancerMoveCount < 30 && grid.Blocks
                           .FirstOrDefault(block => block.name == $"Square {index + dancerMoveCount}")
                           .IsOccupied(out otherDancer);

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

        // Square 27 is the 'House of Water'.Landing on this square sends the piece back to Square 15,
        // the 'House of Life'. If it's occupied then move it back to the first available slot
        if (targetIndex == HouseOfWaterSquare)
        {
            int newTargetIndex = HouseOfWaterSquare;
            var block = grid.Blocks[newTargetIndex];
            var otherDancerName = (currentPlayer == Player.Red ? Player.Blue : Player.Red).ToString();
            while (block.HasDancer(currentPlayer.ToString()) || block.HasDancer(otherDancerName))
            {
                newTargetIndex--;
                block = grid.Blocks[newTargetIndex];
            }

            for (int i = targetIndex; i >= HouseOfLifeSquare; i--)
            {
                yield return DancerAnimation(dancer, i);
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

        // Let's determine if the player can move, and if they can't, throw up the can't move dialog
        //var allDancers = grid.Blocks.Where(b => b.HasDancer(currentPlayer.ToString()));
        //int validMoves = 0;
        //foreach (var dancer in allDancers)
        //{
        //    if (IsSelectionValid(dancer) == SelectionMode.Valid)
        //    {
        //        validMoves++;
        //    }
        //}

        //if (validMoves == 0)
        //{
        //    cannotMoveDialog.SetDancer(currentPlayer == Player.Blue ? 0 : 1);
        //    cannotMoveDialog.gameObject.SetActive(true);
        //    gameState = GameState.CannotMove;
        //}
        //else
        //{
        //    gameState = GameState.SelectDancer;
        //}

        gameState = gameState == GameState.FirstMove ? GameState.FirstMove : GameState.SelectDancer;
    }

    private void SelectionManager_BlockSelected(object sender, EventArgs e)
    {
        StartCoroutine(MoveAndSwapDancers(ChooseNextState));
    }
}
