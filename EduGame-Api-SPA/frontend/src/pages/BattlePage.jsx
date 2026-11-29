import { useState } from "react";
import { startBattle } from "../services/battleApi";
import "./BattlePage.css";

 

// Temporary question until the backend API is connected.

const question = {

  questionText: "What does HTTPS protect?",

  options: {

    A: "Only images",

    B: "Communication between browser and server",

    C: "The computer screen",

    D: "Nothing"

  },

  correctOption: "B"

};

 

const moves = [

  { name: "Light", label: "Light Attack", cost: 0 },

  { name: "Heavy", label: "Heavy Attack", cost: 3 },

  { name: "Block", label: "Block", cost: 0 },

  { name: "Heal", label: "Heal", cost: 12 },

  { name: "Fireball", label: "Fireball", cost: 10 },

  { name: "Poison", label: "Poison", cost: 8 }

];

 
function initialGame() {

  return {

    playerHealth: 100,

    enemyHealth: 100,

    specialPoints: 0,

    questionAnswered: false,

    poisonTurns: 0,

    gameOver: false,

    battleMessage: "Answer the question to continue."

  };}



export default function BattlePage() {

  const [game, setGame] = useState(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  async function handleStart() {
   setBusy(true);
   setError("");

   try {
     setGame(await startBattle());
   } catch (err) {
     setError(err.response?.data?.message ?? "Could not start the battle.");
   } finally {
     setBusy(false);
   }
 }

  function answerQuestion(option) {

    if (game.questionAnswered || game.gameOver) return;
    const correct = option === question.correctOption;


    setGame(previous => ({
      ...previous,
      questionAnswered: true,
      specialPoints: previous.specialPoints + (correct ? 4 : 0),
      battleMessage: correct
        ? "Correct! You earned 4 SP. Choose a move."
        : "Incorrect! You can still choose a move."
    }));
  }

 

  // Temporary battle simulation. Backend will replace this later.

  function useMove(move) {

    setGame(previous => {
      if (!previous.questionAnswered || previous.gameOver) return previous;

 

      const selected = moves.find(item => item.name === move);
      if (!selected || previous.specialPoints < selected.cost) return previous;
      if (move === "Heal" && previous.playerHealth === 100) return previous;

 

      let playerHP = previous.playerHealth;

      let enemyHP = previous.enemyHealth;

      let poisonTurns = previous.poisonTurns;

 

      if (move === "Light") enemyHP -= 9;

      if (move === "Heavy") enemyHP -= 15;

      if (move === "Fireball") enemyHP -= 30;

      if (move === "Heal") playerHP = Math.min(100, playerHP + 40);

      if (move === "Poison") poisonTurns = 5;

 

      enemyHP = Math.max(0, enemyHP);

 

      if (enemyHP > 0 && poisonTurns > 0) {

        enemyHP = Math.max(0, enemyHP - 6);

        poisonTurns--;

      }

 

      if (enemyHP > 0) {

        playerHP = Math.max(0, playerHP - (move === "Block" ? 4 : 8));

      }

 

      const gameOver = playerHP === 0 || enemyHP === 0;

 

      return {

        ...previous,

        playerHealth: playerHP,

        enemyHealth: enemyHP,

        specialPoints: previous.specialPoints - selected.cost,

        poisonTurns,

        questionAnswered: false,

        gameOver,

        battleMessage: gameOver

          ? enemyHP === 0 ? "Victory!" : "Defeat!"

          : `You used ${selected.label}! Answer the next question.`

      };

    });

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

          {game.poisonTurns > 0 && (

            <small>Poisoned: {game.poisonTurns} turns</small>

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

            {game.gameOver && (

              <button onClick={() => setGame(initialGame())}>

                Play Again

              </button>

            )}

          </div>

 

          {!game.gameOver && !game.questionAnswered && (

            <div className="battle-questions">

              <strong>{question.questionText}</strong>

              {Object.entries(question.options).map(([key, value]) => (

                <button key={key} onClick={() => answerQuestion(key)}>

                  {key}. {value}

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