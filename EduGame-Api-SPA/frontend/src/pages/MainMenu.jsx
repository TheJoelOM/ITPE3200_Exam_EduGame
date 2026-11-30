import { useEffect, useState } from "react";
import { loadStudy } from "../services/studyApi";
import "./MainMenu.css";

// Start page: play the standard game, choose a saved adventure or create a new one.
export default function MainMenu({ signedIn, starting, onPlay, onCreate, onSignIn }) {
  const [showAdventures, setShowAdventures] = useState(false);
  const [adventures, setAdventures] = useState(null);
  const [loadError, setLoadError] = useState("");

  // Load the user's adventures the first time the list is opened.
  useEffect(() => {
    if (!showAdventures || !signedIn) return;

    loadStudy("adventures")
      .then(rows => setAdventures(rows))
      .catch(() => setLoadError("Could not load your adventures. Check that you are signed in and the API is running."));
  }, [showAdventures, signedIn]);

  // Shows the saved adventures, or sends the user to sign in first.
  function openAdventures() {
    if (signedIn) setShowAdventures(true);
    else onSignIn();
  }

  return (
    <main className="game-menu">
      <header className="game-menu-intro">
        <h1>EduGame</h1>
        <p>Answer course questions to power up your moves.</p>
      </header>

      <div className="game-menu-options">
        <section>
          <h2>Standard Game</h2>
          <p>Jump into battle with the built-in questions.</p>
          <button type="button" disabled={starting} onClick={() => onPlay()}>
            Play Standard
          </button>
        </section>

        <section>
          <h2>My Adventures</h2>
          <p>Choose a saved adventure and battle with questions from its subjects.</p>
          <button
            type="button"
            disabled={starting}
            aria-expanded={signedIn ? showAdventures : undefined}
            aria-controls={signedIn ? "saved-adventures" : undefined}
            onClick={openAdventures}
          >
            {signedIn ? "Choose an Adventure" : "Sign in to Play"}
          </button>
        </section>

        <section>
          <h2>Custom Adventure</h2>
          <p>Give your adventure a name and choose which subjects to practise.</p>
          <button type="button" disabled={starting} onClick={onCreate}>
            Create an Adventure
          </button>
        </section>
      </div>

      <section id="saved-adventures" hidden={!showAdventures || !signedIn}>
        <h2>Choose a saved adventure</h2>
        {loadError && <p role="alert">{loadError}</p>}
        {!loadError && adventures === null && <p role="status">Loading adventures…</p>}
        {adventures?.length === 0 && <p>Create an adventure first to play it here.</p>}
        {adventures?.length > 0 && (
          <ul>
            {adventures.map(adventure => (
              <li key={adventure.id}>
                <span>{adventure.name}</span>
                <button
                  type="button"
                  disabled={starting}
                  aria-label={`Play ${adventure.name}`}
                  onClick={() => onPlay(adventure)}
                >
                  Play
                </button>
              </li>
            ))}
          </ul>
        )}
      </section>
      {starting && <p role="status">Starting battle…</p>}
    </main>
  );
}
