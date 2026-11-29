import BattlePage from "./pages/BattlePage";
import { useState } from "react";
import QuestionsPage from "./pages/QuestionsPage";
 

function App() {
  const [page, setPage] = useState("battle");
  const [token, setToken] = useState("");

  return (
    <>
      <nav aria-label="Game pages">
        <button
          aria-pressed={page === "battle"}
          onClick={() => setPage("battle")}
        >
          Battle
        </button>
        <button
          aria-pressed={page === "questions"}
          onClick={() => setPage("questions")}
        >
          Questions
        </button>
      </nav>

      <div hidden={page !== "battle"}><BattlePage key={token} token={token} /></div>
      <div hidden={page !== "questions"}><QuestionsPage token={token} setToken={setToken} /></div>
    </>
  );
}

 

export default App;