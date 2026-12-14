import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { describe, expect, it, vi } from 'vitest'
import { OtpInput } from './OtpInput'

function Harness({ onComplete }: { onComplete: (v: string) => void }) {
  const [value, setValue] = useState('')
  return <OtpInput value={value} onChange={setValue} onComplete={onComplete} />
}

describe('OtpInput', () => {
  it('moves focus while typing and completes after four digits', async () => {
    const onComplete = vi.fn()
    render(<Harness onComplete={onComplete} />)
    const boxes = screen.getAllByRole('textbox')
    expect(boxes).toHaveLength(4)
    await userEvent.type(boxes[0], '4567')
    expect(boxes.map((b) => (b as HTMLInputElement).value).join('')).toBe('4567')
    expect(onComplete).toHaveBeenCalledWith('4567')
  })

  it('accepts a pasted code and ignores non-digits', async () => {
    const onComplete = vi.fn()
    render(<Harness onComplete={onComplete} />)
    const boxes = screen.getAllByRole('textbox')
    boxes[0].focus()
    await userEvent.paste('12-34')
    expect(onComplete).toHaveBeenCalledWith('1234')
  })

  it('clears the previous digit on backspace from an empty box', async () => {
    const onComplete = vi.fn()
    render(<Harness onComplete={onComplete} />)
    const boxes = screen.getAllByRole('textbox')
    await userEvent.type(boxes[0], '12')
    await userEvent.keyboard('{Backspace}')
    expect((boxes[1] as HTMLInputElement).value).toBe('')
    expect((boxes[0] as HTMLInputElement).value).toBe('1')
  })
})
