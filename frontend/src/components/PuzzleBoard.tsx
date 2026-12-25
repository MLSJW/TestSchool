import type { PuzzleState, Slot } from '../types/school'

export function PuzzleBoard({
    puzzle,
    image,
    onPlace,
    selected,
    busy,
}: {
    puzzle: PuzzleState
    image: (piece: number) => string
    onPlace?: (slot: Slot) => void
    selected?: boolean
    busy?: boolean
}) {
    return (
        <div
            className="puzzle-board"
            style={{
                aspectRatio: `${puzzle.width} / ${puzzle.height}`,
                width: `min(100%, ${(480 * puzzle.width) / puzzle.height}px)`,
            }}
        >
            {puzzle.slots.map((slot, index) => {
                const placed = puzzle.placed.find((piece) => piece.x === slot.x && piece.y === slot.y)
                const style = {
                    left: `${(slot.x / puzzle.width) * 100}%`,
                    top: `${(slot.y / puzzle.height) * 100}%`,
                    width: `${(slot.width / puzzle.width) * 100}%`,
                    height: `${(slot.height / puzzle.height) * 100}%`,
                }
                const key = `${slot.x}:${slot.y}`
                const className = placed ? 'slot placed' : 'slot'
                const label = `Ячейка ${index + 1}`
                const content = placed ? (
                    <img src={image(placed.id)} alt={onPlace ? '' : `${label}: фрагмент установлен`} />
                ) : (
                    index + 1
                )
                if (!onPlace)
                    return (
                        <div className={`${className} slot-preview`} key={key} style={style}>
                            {content}
                        </div>
                    )
                return (
                    <button
                        key={key}
                        className={className}
                        style={style}
                        type="button"
                        aria-label={label}
                        disabled={!!placed || !puzzle.ownPiece || busy}
                        onDragOver={(event) => {
                            if (!placed && puzzle.ownPiece) event.preventDefault()
                        }}
                        onDrop={(event) => {
                            event.preventDefault()
                            if (
                                !placed &&
                                event.dataTransfer.getData('text/plain') === String(puzzle.ownPiece?.id)
                            )
                                onPlace(slot)
                        }}
                        onClick={() => {
                            if (selected) onPlace(slot)
                        }}
                    >
                        {content}
                    </button>
                )
            })}
        </div>
    )
}
