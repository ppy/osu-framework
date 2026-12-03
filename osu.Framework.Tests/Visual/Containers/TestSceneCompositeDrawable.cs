// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osuTK;
using osuTK.Graphics;

namespace osu.Framework.Tests.Visual.Containers
{
    public partial class TestSceneCompositeDrawable : FrameworkTestScene
    {
        [Test]
        public void TestSortWithComparerChange()
        {
            SortableComposite composite = null;
            Drawable firstItem = null;
            Drawable lastItem = null;

            AddStep("add composite", () => Child = composite = new SortableComposite());

            AddStep("reverse comparer", () =>
            {
                firstItem = composite.InternalChildren[0];
                lastItem = composite.InternalChildren[^1];

                for (int i = 0; i < composite.InternalChildren.Count; i++)
                    ((SortableBox)composite.InternalChildren[i]).Id = composite.InternalChildren.Count - 1 - i;
                composite.Sort();
            });

            AddAssert("children reversed", () => composite.InternalChildren[0] == lastItem && composite.InternalChildren[^1] == firstItem);
        }

        [Test]
        public void TestChangeChildDepthFailsIfNotCalledOnDirectChild()
        {
            Container parent = null;
            Container nestedChild = null;

            AddStep("create hierarchy", () => Child = parent = new Container
            {
                Child = new Container
                {
                    Child = nestedChild = new Container()
                }
            });

            AddStep("bad change child depth call fails", () => Assert.Throws<InvalidOperationException>(() => parent.ChangeChildDepth(nestedChild, 10)));
        }

        /// <summary>
        /// Ensures that <see cref="Framework.Graphics.Transforms.Transformable.ClearTransforms"/> does not discard auto-sizing indefinitely.
        /// </summary>
        [Test]
        public void TestClearTransformsOnDelayedAutoSize()
        {
            Container container = null;
            bool clearedTransforms = false;

            AddStep("create hierarchy", () =>
            {
                Child = container = new Container
                {
                    Masking = true,
                    AutoSizeAxes = Axes.Both,
                    AutoSizeDuration = 1000,
                    Child = new Box { Size = new Vector2(100) },
                };

                clearedTransforms = false;

                container.OnAutoSize += () => Schedule(() =>
                {
                    if (clearedTransforms)
                        return;

                    container.ClearTransforms();
                    clearedTransforms = true;
                });
            });

            AddAssert("transforms cleared", () => clearedTransforms);
            AddUntilStep("container still autosized", () => container.Size == new Vector2(100));
        }

        [Test]
        [Ignore("Disabled for performance reasons, see https://github.com/ppy/osu-framework/blob/86ab98475238c0773dfede8965091f0e53074408/osu.Framework/Graphics/Containers/CompositeDrawable.cs#L252-L256")]
        public void TestFlattening()
        {
            DrawNodeInspectingContainer container = null;

            AddStep("create container", () => Child = container = new DrawNodeInspectingContainer
            {
                Size = new Vector2(200),
                Child = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Child = new Box { RelativeSizeAxes = Axes.Both }
                }
            });

            AddUntilStep("draw nodes generated", () => container.ChildWasFlattened.HasValue);
            AddAssert("child flattened", () => container.ChildWasFlattened == true);
        }

        [Test]
        public void TestCustomDrawNodeNotFlattened()
        {
            DrawNodeInspectingContainer container = null;

            AddStep("create container", () => Child = container = new DrawNodeInspectingContainer
            {
                Size = new Vector2(200),
                Child = new CustomDrawNodeContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Child = new Box { RelativeSizeAxes = Axes.Both }
                }
            });

            AddUntilStep("draw nodes generated", () => container.ChildWasFlattened.HasValue);
            AddAssert("child not flattened", () => container.ChildWasFlattened == false);
        }

        private partial class DrawNodeInspectingContainer : Container
        {
            public bool? ChildWasFlattened { get; private set; }

            protected override bool CanBeFlattened => false;

            internal override DrawNode GenerateDrawNodeSubtree(ulong frame, int treeIndex, bool forceNewDrawNode)
            {
                var node = base.GenerateDrawNodeSubtree(frame, treeIndex, forceNewDrawNode);

                var children = (node as ICompositeDrawNode)?.Children;

                ChildWasFlattened = children?.Count == 1 ? children[0] is not ICompositeDrawNode : null;

                return node;
            }
        }

        private partial class CustomDrawNodeContainer : Container
        {
            protected override DrawNode CreateDrawNode() => new CustomCompositeDrawNode(this);

            private class CustomCompositeDrawNode : CompositeDrawableDrawNode
            {
                public CustomCompositeDrawNode(CompositeDrawable source)
                    : base(source)
                {
                }
            }
        }

        private partial class SortableComposite : CompositeDrawable
        {
            public SortableComposite()
            {
                Anchor = Anchor.Centre;
                Origin = Anchor.Centre;
                AutoSizeAxes = Axes.Both;

                for (int i = 0; i < 128; i++)
                {
                    AddInternal(new SortableBox
                    {
                        Id = i,
                        Colour = new Color4(i / 255f, i / 255f, i / 255f, 1.0f),
                        Position = new Vector2(3 * i),
                        Size = new Vector2(50)
                    });
                }
            }

            public void Sort() => SortInternal();

            protected override int Compare(Drawable x, Drawable y)
                => ((SortableBox)x).Id.CompareTo(((SortableBox)y).Id);
        }

        private partial class SortableBox : Box
        {
            public int Id;
        }
    }
}
