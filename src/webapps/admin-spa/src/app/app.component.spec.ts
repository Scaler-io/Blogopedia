import { TestBed } from '@angular/core/testing';
import { RouterModule } from '@angular/router';
import { provideMockStore, MockStore } from '@ngrx/store/testing';
import { App } from './app.component';
import { setMobileView } from './state/mobile-view/mobile-view.action';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RouterModule.forRoot([])],
      declarations: [App],
      providers: [provideMockStore()],
    }).compileComponents();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should publish the viewport size to the store', async () => {
    const store = TestBed.inject(MockStore);
    const dispatch = vi.spyOn(store, 'dispatch');

    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();

    expect(dispatch).toHaveBeenCalledWith(setMobileView({ isMobile: expect.any(Boolean) as unknown as boolean }));
  });
});
