import { useState } from "react";
import BattlePage from "./pages/BattlePage";
import MainMenu from "./pages/MainMenu";
import QuestionsPage from "./pages/QuestionsPage";
import StudyPage from "./pages/StudyPage";
import { startBattle } from "./services/battleApi";

// Main component. It keeps track of which page is shown and whether the user is signed in.
// The pages are switched with state instead of a router, so this stays a single page.
function App() {
  const [page, setPage] = useState("menu");
  // The token is saved in localStorage so the user stays signed in after a page refresh.
  const [token, setToken] = useState(localStorage.getItem("token") ?? "");
  const [battle, setBattle] = useState(null);
  const [starting, setStarting] = useState(false);
  const [startError, setStartError] = useState("");

  const signedIn = token !== "";

  // Saves or removes the login token, both in state and in localStorage.
  function saveToken(newToken) {
    if (newToken) {
      localStorage.setItem("token", newToken);
    } else {
      localStorage.removeItem("token");
    }
    setToken(newToken);
  }

  function navigate(destination) {
    setStartError("");
    setPage(destination);
  }

  // Starts a battle (the standard game if no adventure is given) and opens the battle page.
  async function play(adventure = null) {
    setStarting(true);
    setStartError("");

    try {
      const initialGame = await startBattle(adventure?.id);
      setBattle({ adventure, initialGame });
      setPage("battle");
    } catch (error) {
      setStartError(error.response?.data?.message ?? "Could not start the game. Check that the API is running.");
    } finally {
      setStarting(false);
    }
  }

  return (
    <>
      {/* The navigation is hidden during a battle. */}
      {page !== "battle" && (
        <nav className="game-nav" aria-label="Game pages">
          <button type="button" disabled={starting} aria-current={page === "menu" ? "page" : undefined} onClick={() => navigate("menu")}>Main Menu</button>
          <button type="button" disabled={starting} aria-current={page === "questions" ? "page" : undefined} onClick={() => navigate("questions")}>Questions</button>
          <button type="button" disabled={starting} aria-current={page === "subjects" ? "page" : undefined} onClick={() => navigate("subjects")}>Subjects</button>
          <button type="button" disabled={starting} aria-current={page === "adventures" ? "page" : undefined} onClick={() => navigate("adventures")}>Adventures</button>
        </nav>
      )}

      {startError && <p className="game-start-error" role="alert">{startError}</p>}

      {page === "menu" && (
        <MainMenu
          signedIn={signedIn}
          starting={starting}
          onPlay={play}
          onCreate={() => navigate("adventures")}
          onSignIn={() => navigate("questions")}
        />
      )}

      {page === "battle" && battle && (
        <BattlePage
          adventure={battle.adventure}
          initialGame={battle.initialGame}
          onBack={() => navigate("menu")}
        />
      )}

      {page === "questions" && (
        <QuestionsPage
          signedIn={signedIn}
          onSignIn={saveToken}
          onSignOut={() => saveToken("")}
          openSubjects={() => navigate("subjects")}
        />
      )}

      {(page === "subjects" || page === "adventures") && (
        <StudyPage
          key={page}
          resource={page}
          signedIn={signedIn}
          openQuestions={() => navigate("questions")}
          openSubjects={() => navigate("subjects")}
          onPlay={play}
          starting={starting}
        />
      )}
    </>
  );
}

export default App;
