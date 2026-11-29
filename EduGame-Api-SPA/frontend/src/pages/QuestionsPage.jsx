import { useEffect, useState } from "react";
import {
  createQuestion,
  getQuestions,
  login,
  register,
} from "../services/questionsApi";

const questionFields = [
  ["questionText", "Question"],
  ["optionA", "Option A"],
  ["optionB", "Option B"],
  ["optionC", "Option C"],
  ["optionD", "Option D"],
  ["subject", "Subject"],
];

function getErrorMessage(error, fallback) {
  const data = error.response?.data;
  const validationMessage = Object.values(data?.errors ?? {}).flat()[0];

  return validationMessage ?? data?.message ?? fallback;
}

export default function QuestionsPage({ token, setToken }) {
  const [questions, setQuestions] = useState([]);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    getQuestions()
      .then(setQuestions)
      .catch(() => setError("Could not load questions. Check that the API is running."));
  }, []);

  async function handleAccount(event) {
    event.preventDefault();
    const { email, password } = Object.fromEntries(new FormData(event.currentTarget));
    const registering = event.nativeEvent.submitter?.value === "register";

    setBusy(true);
    setError("");
    setMessage("");

    try {
      if (registering) {
        await register(email, password);
        setMessage("Account created. Click Sign in with the same email and password.");
      } else {
        setToken(await login(email, password));
        setMessage("Signed in. You can now create a question.");
      }
    } catch (err) {
      setError(getErrorMessage(err, registering
        ? "Could not register. Check the email and password."
        : "Could not sign in. Check your email and password."));
    } finally {
      setBusy(false);
    }
  }

  async function handleCreate(event) {
    event.preventDefault();
    const form = event.currentTarget;
    const question = Object.fromEntries(new FormData(form));

    setBusy(true);
    setError("");
    setMessage("");

    try {
      await createQuestion(question, token);
      form.reset();
      setMessage("Question saved.");
    } catch (err) {
      setError(getErrorMessage(err, "Could not save the question."));
      return;
    } finally {
      setBusy(false);
    }

    try {
      setQuestions(await getQuestions());
    } catch {
      setError("Your question was saved. Refresh the page to reload the list.");
    }
  }

  return (
    <main>
      <h1>Questions</h1>
      {error && <p role="alert">{error}</p>}
      {message && <p role="status">{message}</p>}

      {token ? (
        <>
          <button onClick={() => {
            setToken("");
            setError("");
            setMessage("Signed out.");
          }} disabled={busy}>
            Sign out
          </button>

          <h2>Create a question</h2>
          <form onSubmit={handleCreate}>
            {questionFields.map(([name, label]) => (
              <p key={name}>
                <label>
                  {label}{" "}
                  <input
                    name={name}
                    required
                    maxLength={name === "questionText" ? 250 : undefined}
                  />
                </label>
              </p>
            ))}

            <p>
              <label>
                Correct option{" "}
                <select name="correctOption" required defaultValue="">
                  <option value="" disabled>Choose an option</option>
                  {["A", "B", "C", "D"].map(option => (
                    <option key={option}>{option}</option>
                  ))}
                </select>
              </label>
            </p>

            <p>
              <label>
                Difficulty{" "}
                <select name="difficulty" defaultValue="Easy">
                  <option>Easy</option>
                  <option>Medium</option>
                  <option>Hard</option>
                </select>
              </label>
            </p>

            <button type="submit" disabled={busy}>Save question</button>
          </form>
        </>
      ) : (
        <form onSubmit={handleAccount}>
          <p>
            <label>Email <input name="email" type="email" required /></label>
          </p>
          <p>
            <label>Password <input name="password" type="password" required /></label>
          </p>
          <button type="submit" value="login" disabled={busy}>Sign in</button>{" "}
          <button type="submit" value="register" disabled={busy}>Register</button>
        </form>
      )}

      <h2>Question list</h2>
      <ul>
        {questions.map(question => (
          <li key={question.id}>
            {question.questionText} · {question.subject} · {question.difficulty}
          </li>
        ))}
      </ul>
    </main>
  );
}