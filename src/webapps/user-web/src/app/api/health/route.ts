import { NextResponse } from 'next/server';

export function GET() {
  return NextResponse.json(
    {
      status: 'Healthy',
      service: 'Blogopedia.UserWeb',
    },
    { status: 200 },
  );
}
