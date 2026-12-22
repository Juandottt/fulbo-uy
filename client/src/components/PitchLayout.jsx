/** The screens without a menu: the name of the app over the grass, and one sheet on top. */
export default function PitchLayout({ children, titleTag = 'h1' }) {
  const Title = titleTag
  return (
    <div className="pitch min-h-screen px-4 py-10 flex flex-col items-center sm:justify-center">
      <main className="w-full max-w-sm">
        <Title className="text-4xl font-bold text-white text-center mb-6">FulboUY</Title>
        <div className="bg-white rounded-xl p-5">{children}</div>
      </main>
    </div>
  )
}
