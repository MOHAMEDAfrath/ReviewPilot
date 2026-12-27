export function FindingMarks({ count }: { count: number }) {
    if (count == 0) return <span className="clean">✓ Clean</span>

    return (
        <>
            <strong>{count}</strong>
            <span className="marks">
                {Array.from({ length: Math.min(count,10) }, (_, i) => <span key={i} />)}
            </span>
        </>
    )
}