import { PRIVACY_VERSION } from '../privacy'

const CONTACT = 'juanconstantinb@gmail.com'

function Section({ title, children }) {
  return (
    <section className="space-y-2">
      <h2 className="text-xl font-bold">{title}</h2>
      {children}
    </section>
  )
}

const List = ({ children }) => <ul className="list-disc pl-5 space-y-1">{children}</ul>

/** Changing this text means a new PRIVACY_VERSION (see privacy.js). */
export default function PrivacyPage() {
  return (
    <main className="max-w-2xl mx-auto bg-white min-h-screen px-4 py-6 space-y-6">
      <header>
        <h1 className="text-[28px] leading-tight font-bold">Aviso de privacidad de FulboUY</h1>
        <p className="text-soft">Versión {PRIVACY_VERSION}</p>
      </header>

      <Section title="Quién es responsable">
        <p>
          Juan Constantin, de Uruguay, que hace y administra FulboUY. Para cualquier pedido sobre tus datos, escribí a{' '}
          <a href={`mailto:${CONTACT}`} className="link break-all">{CONTACT}</a>
        </p>
      </Section>

      <Section title="Qué se guarda">
        <List>
          <li><b>Si creás una cuenta:</b> tu email, tu contraseña transformada para que nadie la pueda leer y, si creás tu perfil, tu nombre y cómo te calificás.</li>
          <li><b>Si te anotás con un link:</b> el nombre que escribas.</li>
          <li><b>En cada partido:</b> tu equipo, si el organizador marcó tu pago y el nivel del 1 al 10 que él te pone.</li>
          <li><b>Como prueba:</b> cuándo aceptaste este aviso y qué versión.</li>
        </List>
        <p>Tu dirección de internet se usa un rato, sin guardarla en la base de datos, para frenar a quien prueba contraseñas. Tu sesión queda guardada en tu navegador hasta que salís. No hay publicidad ni seguimiento.</p>
      </Section>

      <Section title="Para qué se usa y quién lo ve">
        <p>Solo para organizar los partidos: saber quién juega, armar los equipos y llevar la cuenta de los pagos. Los equipos se proponen con una cuenta automática que empareja la suma de los niveles; el organizador los puede cambiar.</p>
        <List>
          <li>El organizador y los jugadores con cuenta del mismo partido ven tu nombre, tu equipo y si pagaste. Cualquiera de ellos puede compartir la imagen de los equipos, con tu nombre.</li>
          <li>Tu nivel lo ven solo el organizador y quien administra FulboUY. Si preguntás, te lo decimos.</li>
          <li>Tu email lo ve solo quien administra FulboUY.</li>
        </List>
        <p>Los datos no se venden ni se usan para otra cosa.</p>
      </Section>

      <Section title="Dónde se guardan: fuera de Uruguay">
        <p>En servidores de Microsoft Azure en <b>Sudáfrica</b>. Microsoft los guarda por encargo de FulboUY, mientras dure el plazo de abajo. Sudáfrica no figura en las listas de países con protección adecuada que publicó la autoridad uruguaya y que consultamos. Por eso te pedimos que aceptes expresamente que tus datos se guarden ahí.</p>
      </Section>

      <Section title="Hasta cuándo">
        <p>Hasta que pidas borrarlos o hasta que termine la prueba, a más tardar el <b>25 de abril de 2027</b>. Las copias de respaldo se borran solas hasta 7 días después. Si FulboUY sigue más allá de esa fecha, te vamos a pedir que aceptes un aviso nuevo.</p>
      </Section>

      <Section title="Tus derechos">
        <p>Podés pedir gratis ver tus datos, corregirlos, actualizarlos, completarlos o borrarlos. Escribí al email de arriba, contando en qué partido te anotaste si no tenés cuenta. La respuesta llega en 5 días hábiles como máximo.</p>
        <p>Si un partido ya se jugó, al borrarte queda «Jugador borrado» en tu lugar, para no cambiar las cuentas de los demás.</p>
        <p>También podés reclamar ante la <a href="https://www.gub.uy/unidad-reguladora-control-datos-personales/" className="link">Unidad Reguladora y de Control de Datos Personales</a></p>
      </Section>

      <Section title="Si no aceptás">
        <p>Dar tus datos es voluntario, pero sin email no se puede crear una cuenta y sin nombre no te podés anotar. Podés pedirle al organizador que te sume por fuera de la app. Si das datos falsos, el organizador puede no reconocerte o no podemos ayudarte con tu cuenta.</p>
      </Section>

      <Section title="Mayores de 18">
        <p>Esta prueba es para mayores de 18 años. No anotes a menores.</p>
      </Section>
    </main>
  )
}
