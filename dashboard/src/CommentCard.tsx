import type { CommentDto } from './api/types'
import { CopyButton } from './CopyButton'
import { findingId } from './findingId'

export function CommentCard({ comment }: { comment: CommentDto }) {
  return (
    <article className="comment" id={findingId(comment)}>
      <h3>{comment.ruleId}</h3>
      <p>{comment.path}:{comment.line}</p>
      <p>{comment.body}</p>
      {comment.suggestion && (
        <div className="fix">
          <div className="fix-bar">
            <span>Replace line {comment.line} with</span>
            <CopyButton text={comment.suggestion} />
          </div>
          <pre><code>{comment.suggestion}</code></pre>
        </div>
      )}
    </article>
  )
}
