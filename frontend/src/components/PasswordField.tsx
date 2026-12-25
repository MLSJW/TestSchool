import { useId, useState } from 'react'

export function PasswordField({
    label = 'Пароль',
    autoComplete,
}: {
    label?: string
    autoComplete: 'current-password' | 'new-password'
}) {
    const [visible, setVisible] = useState(false)
    const id = useId()
    return (
        <div
            onBlur={(event) => {
                if (!event.currentTarget.contains(event.relatedTarget)) setVisible(false)
            }}
        >
            <label htmlFor={id}>{label}</label>
            <div className="password-field">
                <input
                    id={id}
                    name="password"
                    type={visible ? 'text' : 'password'}
                    autoComplete={autoComplete}
                    autoCapitalize="none"
                    spellCheck={false}
                    required
                    maxLength={256}
                />
                <button
                    type="button"
                    className="plain"
                    aria-controls={id}
                    onClick={() => setVisible(!visible)}
                >
                    {visible ? 'Скрыть' : 'Показать'}
                </button>
            </div>
        </div>
    )
}
