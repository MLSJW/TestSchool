import type { ReactNode } from 'react'
import type { Session } from '../types/school'

export function SchoolLayout({
    session,
    path,
    children,
    logout,
}: {
    session: Session
    path: string
    children: ReactNode
    logout: () => void
}) {
    const working = session.role === 'Student' && /^\/work\/\d+$/.test(path)
    const links =
        session.role === 'Teacher'
            ? [
                  ['/', 'Работы'],
                  ['/students', 'Ученики'],
                  ['/bank', 'Банк заданий'],
                  ['/images', 'Изображения'],
              ]
            : [['/', 'Мои работы']]

    return (
        <>
            <header className="topbar">
                <div className="shell topbar-inner">
                    <span className="brand">SchoolTest</span>
                    {!working && (
                        <nav aria-label="Разделы">
                            {links.map(([href, title]) => (
                                <a
                                    key={href}
                                    href={`#${href}`}
                                    aria-current={path === href ? 'page' : undefined}
                                >
                                    {title}
                                </a>
                            ))}
                        </nav>
                    )}
                    <div className="account">
                        <span>{session.login}</span>
                        {!working && (
                            <button className="plain" onClick={logout}>
                                Выйти
                            </button>
                        )}
                    </div>
                </div>
            </header>
            <main className="shell content">{children}</main>
        </>
    )
}
