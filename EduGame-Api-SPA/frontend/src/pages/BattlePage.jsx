import { useState } from "react";

import "./BattlePage.css";

import {
  playMove,
  restartBattle,
  startBattle,
  submitAnswer,
} from "../services/battleApi";





 

const moves = [

  { name: "Light", label: "Light Attack", cost: 0 },

  { name: "Heavy", label: "Heavy Attack", cost: 3 },

  { name: "Block", label: "Block", cost: 0 },

  { name: "Heal", label: "Heal", cost: 12 },

  { name: "Fireball", label: "Fireball", cost: 10 },

  { name: "Poison", label: "Poison", cost: 8 }

];

 




export default function BattlePage({ token }) {

  const [game, setGame] = useState(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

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

function handleStart() {
  return runBattleAction(startBattle);
}

function answerQuestion(option) {
  return runBattleAction(() => submitAnswer(option));
}

function useMove(move) {
  return runBattleAction(() => playMove(move));
}





 
if (!game) {
  return (
    <main className="battle-page">
      <h1>EduGame — Adventure Battle</h1>
      <button onClick={handleStart} disabled={busy}>
        {busy ? "Starting…" : "Start Battle"}
      </button>
      {error && <p role="alert">{error}</p>}
    </main>
  );
}
const currentQuestion = game.currentQuestion;
  return (

    <main className="battle-page">

      <h1>EduGame — Adventure Battle</h1>

 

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

 

        <img

          className="battle-character battle-monster"

          src="/images/game/Enemy1.png"

          alt="Monster"

        />

 

        <img

          className="battle-character battle-player"

          src="/images/game/Player.png"

          alt="Player"

        />

 

        <section className="battle-command-panel">

          <div className="battle-dialogue">

            <p>{game.battleMessage}</p>
            {error && <p role="alert">{error}</p>}

            {game.gameOver && (

              <button disabled={busy} onClick={() => runBattleAction(restartBattle)}>

                Play Again

              </button>

            )}

          </div>

 

          {!game.gameOver && !game.questionAnswered && currentQuestion && (
            <div className="battle-questions">
              <strong>{currentQuestion.questionText}</strong>
             {["A", "B", "C", "D"].map(option => (
              <button
               key={option}
               disabled={busy}
               onClick={() => answerQuestion(option)}
            >
              {option}. {currentQuestion[`option${option}`]}
            </button>
    ))}
  </div>
)}

 

          {!game.gameOver && game.questionAnswered && (

            <div className="battle-move-menu">

              {moves.map(move => (

                <button

                  key={move.name}

                  onClick={() => useMove(move.name)}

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