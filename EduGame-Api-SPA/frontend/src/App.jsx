import { useState } from "react";
import BattlePage from "./pages/BattlePage";
import MainMenu from "./pages/MainMenu";
import QuestionsPage from "./pages/QuestionsPage";
import StudyPage from "./pages/StudyPage";
import { startBattle } from "./services/battleApi";

function App() {
  const [page, setPage] = useState("menu");
  const [token, setToken] = useState("");
  const [subjectVersion, setSubjectVersion] = useState(0);
  const [battle, setBattle] = useState(null);
  const [starting, setStarting] = useState(false);
  const [startError, setStartError] = useState("");

  function navigate(destination) {
    setStartError("");
    setPage(destination);
  }

  async function play(adventure = null) {
    setStarting(true);
    setStartError("");

    try {
      const initialGame = await startBattle(token, adventure?.id);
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
      {page !== "battle" && (
        <nav className="game-nav" aria-label="Game pages">
          {[
            ["menu", "Main Menu"],
            ["questions", "Questions"],
            ["subjects", "Subjects"],
            ["adventures", "Adventures"],
          ].map(([destination, label]) => (
            <button
              key={destination}
              type="button"
              disabled={starting}
              aria-current={page === destination ? "page" : undefined}
              onClick={() => navigate(destination)}
            >
              {label}
            </button>
          ))}
        </nav>
      )}

      {startError && <p className="game-start-error" role="alert">{startError}</p>}

      {page === "menu" && (
        <MainMenu
          token={token}
          starting={starting}
          onPlay={play}
          onCreate={() => navigate("adventures")}
          onSignIn={() => navigate("questions")}
        />
      )}

      {page === "battle" && battle && (
        <BattlePage
          token={token}
          adventure={battle.adventure}
          initialGame={battle.initialGame}
          onBack={() => navigate("menu")}
        />
      )}

      <div hidden={page !== "questions"}>
        <QuestionsPage
          token={token}
          setToken={setToken}
          subjectVersion={subjectVersion}
          openSubjects={() => navigate("subjects")}
        />
      </div>

      {(page === "subjects" || page === "adventures") && (
        <StudyPage
          key={page}
          resource={page}
          token={token}
          openQuestions={() => navigate("questions")}
          openSubjects={() => navigate("subjects")}
          onSubjectsChange={() => setSubjectVersion(version => version + 1)}
          onPlay={play}
          starting={starting}
        />
      )}
    </>
  );
}

export default App;
