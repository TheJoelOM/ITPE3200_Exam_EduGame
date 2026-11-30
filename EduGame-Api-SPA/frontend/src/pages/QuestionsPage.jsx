import { useEffect, useState } from "react";
import {
  createQuestion,
  deleteQuestion,
  getQuestion,
  getQuestions,
  login,
  register,
  updateQuestion,
} from "../services/questionsApi";
import { loadStudy } from "../services/studyApi";
import "./StudyPages.css";

const options = ["A", "B", "C", "D"];
const difficulties = ["Easy", "Medium", "Hard"];

// Shows the first validation message from the API if there is one.
function getErrorMessage(error, fallback) {
  const data = error.response?.data;
  if (data?.errors) {
    const messages = Object.values(data.errors).flat();
    if (messages.length > 0) return messages[0];
  }
  return data?.message ?? fallback;
}

// Questions page: sign in / register, create and edit questions,
// and search the question list (text, subject and difficulty).
export default function QuestionsPage({ signedIn, onSignIn, onSignOut, openSubjects }) {
  const [questions, setQuestions] = useState(null);
  const [subjectNames, setSubjectNames] = useState(null);
  const [subjectsFailed, setSubjectsFailed] = useState(false);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [editing, setEditing] = useState(null);
  const [filters, setFilters] = useState({});
  const [reloadCount, setReloadCount] = useState(0);
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");

  // Load the question list. Runs again when the filters change or after a save/delete.
  useEffect(() => {
    getQuestions(filters)
      .then(rows => setQuestions(rows))
      .catch(() => {
        setQuestions([]);
        setError("Could not load questions. Check that the API is running.");
      });
  }, [filters, reloadCount, signedIn]);

  // Load the user's subjects for the subject dropdown.
  useEffect(() => {
    if (!signedIn) return;

    loadStudy("subjects")
      .then(rows => setSubjectNames(rows.map(subject => subject.name)))
      .catch(() => setSubjectsFailed(true));
  }, [signedIn]);

  function clearNotices() {
    setError("");
    setMessage("");
  }

  // Signs in and gives the token to App, which saves it.
  async function handleLogin(event) {
    event.preventDefault();
    setBusy(true);
    clearNotices();

    try {
      const token = await login(email, password);
      onSignIn(token);
      setMessage("Signed in.");
    } catch (err) {
      setError(getErrorMessage(err, "Could not sign in. Check your email and password."));
    } finally {
      setBusy(false);
    }
  }

  async function handleRegister() {
    setBusy(true);
    clearNotices();

    try {
      await register(email, password);
      setMessage("Account created. Click Sign in with the same email and password.");
    } catch (err) {
      setError(getErrorMessage(err, "Could not register. Check the email and password."));
    } finally {
      setBusy(false);
    }
  }

  // Creates a new question, or updates the one being edited.
  async function saveQuestion(event) {
    event.preventDefault();
    const form = event.currentTarget;
    const question = Object.fromEntries(new FormData(form));

    setBusy(true);
    clearNotices();

    try {
      if (editing) {
        await updateQuestion(editing.id, question);
      } else {
        await createQuestion(question);
      }

      form.reset();
      setEditing(null);
      setMessage("Question saved.");
      setReloadCount(reloadCount + 1);
    } catch (err) {
      setError(getErrorMessage(err, "Could not save the question."));
    } finally {
      setBusy(false);
    }
  }

  // Loads the full question (with the answer) and opens it in the form.
  async function editQuestion(id) {
    setBusy(true);
    clearNotices();

    try {
      const question = await getQuestion(id);
      setEditing({ id, ...question });
      window.scrollTo({ top: 0, behavior: "smooth" });
    } catch (err) {
      setError(getErrorMessage(err, "Could not open the question."));
    } finally {
      setBusy(false);
    }
  }

  async function removeQuestion(id) {
    if (!window.confirm("Delete this question?")) return;

    setBusy(true);
    clearNotices();

    try {
      await deleteQuestion(id);
      if (editing?.id === id) setEditing(null);
      setMessage("Question deleted.");
      setReloadCount(reloadCount + 1);
    } catch (err) {
      setError(getErrorMessage(err, "Could not delete the question."));
    } finally {
      setBusy(false);
    }
  }

  function signOut() {
    onSignOut();
    setEditing(null);
    setSubjectNames(null);
    clearNotices();
    setMessage("Signed out.");
  }

  // Reads the filter form and reloads the list (the useEffect above runs again).
  function applyFilters(event) {
    event.preventDefault();
    setError("");
    setFilters(Object.fromEntries(new FormData(event.currentTarget)));
  }

  const subjects = subjectNames ?? [];
  // If the question's subject was renamed or deleted, still show it so the question can be saved.
  const editingSubjectMissing = editing !== null && !subjects.includes(editing.subject);
  const canChooseSubject = subjects.length > 0 || editingSubjectMissing;

  return (
    <main className="study-page">
      <header className="study-header">
        <h1>Questions</h1>
        {signedIn && <button type="button" disabled={busy} onClick={signOut}>Sign out</button>}
      </header>
      {error && <p className="study-notice study-error" role="alert">{error}</p>}
      {message && <p className="study-notice" role="status">{message}</p>}

      <div className="study-layout">
        <section className="study-panel" aria-labelledby="question-editor">
          <h2 id="question-editor">
            {!signedIn ? "Sign in or register" : editing ? "Edit question" : "Create a question"}
          </h2>

          {/* Signed in: show the question form. Not signed in: show the login form. */}
          {signedIn ? (
            // The key makes React rebuild the form when we switch to another question.
            <form className="study-form" key={editing ? editing.id : "new"} onSubmit={saveQuestion}>
              <label className="study-field">
                Question
                <textarea name="questionText" defaultValue={editing?.questionText ?? ""} required maxLength={250} rows={3} />
              </label>
              <div className="study-fields">
                {options.map(option => (
                  <label className="study-field" key={option}>
                    Option {option}
                    <input name={"option" + option} defaultValue={editing?.["option" + option] ?? ""} required />
                  </label>
                ))}
              </div>
              <div className="study-fields">
                <label className="study-field">
                  Correct option
                  <select name="correctOption" required defaultValue={editing?.correctOption ?? ""}>
                    <option value="" disabled>Choose an option</option>
                    {options.map(option => <option key={option}>{option}</option>)}
                  </select>
                </label>
                <label className="study-field">
                  Difficulty
                  <select name="difficulty" defaultValue={editing?.difficulty ?? "Easy"}>
                    {difficulties.map(level => <option key={level}>{level}</option>)}
                  </select>
                </label>
              </div>
              <label className="study-field">
                Subject
                <select name="subject" required defaultValue={editing?.subject ?? ""} disabled={busy || !canChooseSubject}>
                  <option value="" disabled>Choose a subject</option>
                  {editingSubjectMissing && <option value={editing.subject}>{editing.subject} (current)</option>}
                  {subjects.map(name => <option key={name} value={name}>{name}</option>)}
                </select>
              </label>

              {subjectNames === null && !subjectsFailed && <p className="study-help" role="status">Loading subjects…</p>}
              {subjectsFailed && (
                <p className="study-help" role="alert">Could not load your subjects. Check the API connection or sign in again.</p>
              )}
              {subjectNames !== null && subjectNames.length === 0 && (
                <p className="study-help">Create a subject before adding a new question.</p>
              )}

              <div className="study-actions">
                <button className="study-primary" type="submit" disabled={busy || !canChooseSubject}>Save question</button>
                {editing && <button type="button" disabled={busy} onClick={() => setEditing(null)}>Cancel</button>}
                {subjectNames !== null && subjectNames.length === 0 && (
                  <button type="button" disabled={busy} onClick={openSubjects}>Manage subjects</button>
                )}
              </div>
            </form>
          ) : (
            <form className="study-form" onSubmit={handleLogin}>
              <label className="study-field">
                Email
                <input type="email" autoComplete="email" required value={email} onChange={event => setEmail(event.target.value)} />
              </label>
              <label className="study-field">
                Password
                <input type="password" required value={password} onChange={event => setPassword(event.target.value)} />
              </label>
              <div className="study-actions">
                <button className="study-primary" type="submit" disabled={busy}>Sign in</button>
                <button type="button" disabled={busy || !email || !password} onClick={handleRegister}>Register</button>
              </div>
            </form>
          )}
        </section>

        <section className="study-panel" aria-labelledby="question-list">
          <h2 id="question-list">Question list</h2>
          <form className="study-form study-filters" onSubmit={applyFilters} onReset={() => setFilters({})}>
            <label className="study-field">Search <input name="text" /></label>
            <div className="study-fields">
              <label className="study-field">Subject <input name="subject" /></label>
              <label className="study-field">
                Difficulty
                <select name="difficulty">
                  <option value="">All difficulties</option>
                  {difficulties.map(level => <option key={level}>{level}</option>)}
                </select>
              </label>
            </div>
            <div className="study-actions">
              <button type="submit" disabled={busy}>Apply filters</button>
              <button type="reset" disabled={busy}>Clear</button>
            </div>
          </form>

          {questions === null && <p className="study-help" role="status">Loading questions…</p>}
          {questions !== null && questions.length === 0 && !error && (
            <p className="study-help">No questions match these filters.</p>
          )}
          {questions !== null && questions.length > 0 && (
            <ul className="study-list">
              {questions.map(question => (
                <li key={question.id}>
                  <div className="study-row-content">
                    <h3>{question.questionText}</h3>
                    <div className="study-tags">
                      <span>{question.subject}</span>
                      <span>{question.difficulty}</span>
                    </div>
                  </div>
                  {signedIn && question.canEdit && (
                    <div className="study-actions">
                      <button type="button" disabled={busy} onClick={() => editQuestion(question.id)}>Edit</button>
                      <button className="study-danger" type="button" disabled={busy} onClick={() => removeQuestion(question.id)}>Delete</button>
                    </div>
                  )}
                </li>
              ))}
            </ul>
          )}
        </section>
      </div>
    </main>
  );
}
