// pages/Contact.jsx
import { useEffect, useState } from "react";
import PageHeader from "../components/PageHeader";
import { useAuth } from "../AuthContext";
import { foutTekst } from "../api/client";

function Contact() {
  const { user } = useAuth();
  const [naam, setNaam] = useState("");
  const [email, setEmail] = useState("");
  const [bericht, setBericht] = useState("");
  const [fouten, setFouten] = useState({});
  const [status, setStatus] = useState("");
  const [bezig, setBezig] = useState(false);

  // e-mailadres automatisch vullen bij inloggen, leegmaken bij uitloggen
  useEffect(() => {
    setEmail(user?.email ?? "");
  }, [user]);

  function isGeldigEmail(waarde) {
    return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(waarde);
  }

  async function handleSubmit(event) {
    event.preventDefault();
    setStatus("");

    const nieuw = {};
    if (naam.trim() === "") nieuw.naam = "Vul je naam in.";
    if (!isGeldigEmail(email.trim())) nieuw.email = "Vul een geldig e-mailadres in.";
    if (bericht.trim().length < 10) nieuw.bericht = "Je bericht moet minimaal 10 tekens bevatten.";
    setFouten(nieuw);

    if (Object.keys(nieuw).length > 0) {
      setStatus("Controleer de foutmeldingen bij de velden.");
      return;
    }

    setBezig(true);
    try {
      const res = await fetch("http://localhost:5173/api/contact", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ naam, emailadres: email, bericht }),
      });

      if (!res.ok) {
        setStatus(foutTekst(res.status));
        return;
      }

      setStatus("Bedankt! Je bericht is verzonden.");
      setNaam("");
      setBericht("");
      setEmail(user?.email ?? ""); // ingelogd: e-mail laten staan
    } catch {
      setStatus("Er ging iets mis bij het versturen. Probeer het later opnieuw.");
    } finally {
      setBezig(false);
    }
  }

  return (
    <>
      <PageHeader eyebrow="Neem contact op" titel="Contact" tekst="Heb je een vraag? Vul dan het contactformulier in." />

      <section className="contact-section">
        <div className="container">
          <form onSubmit={handleSubmit} noValidate>
            <div className="form-group">
              <label htmlFor="name">Naam</label>
              <input type="text" id="name" value={naam} onChange={(e) => setNaam(e.target.value)}
                     aria-describedby="name-error" aria-invalid={fouten.naam ? "true" : undefined} />
              <p className="error-message" id="name-error">{fouten.naam}</p>
            </div>

            <div className="form-group">
              <label htmlFor="email">E-mailadres</label>
              <input type="email" id="email" value={email} onChange={(e) => setEmail(e.target.value)}
                     readOnly={!!user}
                     aria-describedby="email-error" aria-invalid={fouten.email ? "true" : undefined} />
              <p className="error-message" id="email-error">{fouten.email}</p>
            </div>

            <div className="form-group">
              <label htmlFor="message">Bericht</label>
              <textarea id="message" rows="5" value={bericht} onChange={(e) => setBericht(e.target.value)}
                        aria-describedby="message-error" aria-invalid={fouten.bericht ? "true" : undefined} />
              <p className="error-message" id="message-error">{fouten.bericht}</p>
            </div>

            <button className="button" type="submit" disabled={bezig}>
              {bezig ? "Bezig..." : "Verstuur bericht"}
            </button>
            <p id="form-status" role="status" aria-live="polite">{status}</p>
          </form>
        </div>
      </section>
    </>
  );
}

export default Contact;
