import type { CommentDto } from './api/types'

export function CommentCard({ comment }: { comment: CommentDto }) {
  return (
    <article className= "comment">
      <h3>{comment.ruleId}</h3>
      <p>{comment.path}:{comment.line}</p>
      <p>{comment.body}</p>
      {comment.suggestion && <pre><code>{comment.suggestion}</code></pre>}
    </article>
  )
}