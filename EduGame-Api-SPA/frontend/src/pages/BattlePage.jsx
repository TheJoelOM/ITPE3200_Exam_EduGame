import { useState } from "react";
import "./BattlePage.css";
import { playMove, restartBattle, submitAnswer } from "../services/battleApi";

// The moves the player can choose, and how many special points (SP) each one costs.
const moves = [
  { name: "Light", label: "Light Attack", cost: 0 },
  { name: "Heavy", label: "Heavy Attack", cost: 3 },
  { name: "Block", label: "Block", cost: 0 },
  { name: "Heal", label: "Heal", cost: 12 },
  { name: "Fireball", label: "Fireball", cost: 10 },
  { name: "Poison", label: "Poison", cost: 8 },
];

// Battle screen. The server decides everything (damage, SP, game over);
// this page only shows the state it gets back and sends the player's choices.
export default function BattlePage({ adventure, initialGame, onBack }) {
  const [game, setGame] = useState(initialGame);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  // Runs one API call and shows the new game state (or an error message).
  async function runBattleAction(action) {
    setBusy(true);
    setError("");

    try {
      setGame(await action());
    } catch (err) {
      setError(err.response?.data?.message ?? "The battle request failed.");
    } finally {
      setBusy(false);
    }
  }

  function answerQuestion(option) {
    return runBattleAction(() => submitAnswer(option));
  }

  function handleMove(move) {
    return runBattleAction(() => playMove(move));
  }

  function playAgain() {
    return runBattleAction(() => restartBattle(adventure?.id));
  }

  const currentQuestion = game.currentQuestion;

  return (
    <main className="battle-page">
      <button className="back-to-menu" type="button" disabled={busy} onClick={onBack}>
        Main Menu
      </button>
      <h1>{adventure?.name ?? "Standard Game"}</h1>

      <section className="battle-stage">
        <div className="battle-status player-status">
          <strong>PLAYER — {game.playerHealth}/100 HP</strong>
          <div className="hp-track">
            <div style={{ width: `${game.playerHealth}%` }} />
          </div>
          <small>SP: {game.specialPoints}</small>
        </div>

        <div className="battle-status monster-status">
          <strong>MONSTER — {game.enemyHealth}/100 HP</strong>
          <div className="hp-track">
            <div style={{ width: `${game.enemyHealth}%` }} />
          </div>
          {game.enemyPoisonTurnsRemaining > 0 && (
            <small>Poisoned: {game.enemyPoisonTurnsRemaining} turns</small>
          )}
        </div>

        <img className="battle-character battle-monster" src="/images/game/Enemy1.png" alt="Monster" />
        <img className="battle-character battle-player" src="/images/game/Player.png" alt="Player" />

        <section className="battle-command-panel">
          <div className="battle-dialogue">
            <p>{game.battleMessage}</p>
            {error && <p role="alert">{error}</p>}
            {game.gameOver && (
              <button disabled={busy} onClick={playAgain}>Play Again</button>
            )}
          </div>

          {/* Step 1: answer the question. */}
          {!game.gameOver && !game.questionAnswered && currentQuestion && (
            <div className="battle-questions">
              <strong>{currentQuestion.questionText}</strong>
              {["A", "B", "C", "D"].map(option => (
                <button key={option} disabled={busy} onClick={() => answerQuestion(option)}>
                  {option}. {currentQuestion["option" + option]}
                </button>
              ))}
            </div>
          )}

          {/* Step 2: choose a move. Moves the player cannot afford are disabled. */}
          {!game.gameOver && game.questionAnswered && (
            <div className="battle-move-menu">
              {moves.map(move => (
                <button
                  key={move.name}
                  onClick={() => handleMove(move.name)}
                  disabled={
                    busy ||
                    game.specialPoints < move.cost ||
                    (move.name === "Heal" && game.playerHealth === 100)
                  }
                >
                  {move.label} <small>{move.cost} SP</small>
                </button>
              ))}
            </div>
          )}
        </section>
      </section>
    </main>
  );
}
